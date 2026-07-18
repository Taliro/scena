use std::sync::Arc;

use crate::control::WindowBatchMover;
use crate::protocol::{Command, ResponsePayload};

use super::super::{CommandFailure, CommandHandler};

pub struct MoveWindowsCommandHandler {
    mover: Arc<dyn WindowBatchMover>,
}

impl MoveWindowsCommandHandler {
    pub fn new(mover: Arc<dyn WindowBatchMover>) -> Self {
        Self { mover }
    }
}

impl CommandHandler for MoveWindowsCommandHandler {
    fn supports(&self, command: &Command) -> bool {
        matches!(command, Command::MoveWindows { .. })
    }

    fn execute(&self, command: &Command) -> Result<ResponsePayload, CommandFailure> {
        let Command::MoveWindows { windows } = command else {
            return Err(CommandFailure::new(
                "invalid_command",
                "batch move handler received another command",
            ));
        };

        self.mover
            .move_windows(windows)
            .map_err(|error| CommandFailure::new("move_failed", error.to_string()))?;

        Ok(ResponsePayload::WindowsMoved {
            movements: windows.clone(),
        })
    }
}

#[cfg(test)]
mod tests {
    use std::sync::atomic::{AtomicUsize, Ordering};

    use crate::catalog::WindowBounds;
    use crate::control::{ControlError, WindowMove};

    use super::*;

    struct RecordingBatchMover {
        invocation_count: AtomicUsize,
    }

    impl WindowBatchMover for RecordingBatchMover {
        fn move_windows(&self, windows: &[WindowMove]) -> Result<(), ControlError> {
            self.invocation_count.fetch_add(1, Ordering::SeqCst);
            assert_eq!(windows.len(), 2);
            assert_eq!(windows[0].handle, "0x2A");
            assert_eq!(windows[1].bounds.left, 810);
            Ok(())
        }
    }

    #[test]
    fn sends_all_movements_through_one_batch_port_call() {
        let mover = Arc::new(RecordingBatchMover {
            invocation_count: AtomicUsize::new(0),
        });
        let handler = MoveWindowsCommandHandler::new(mover.clone());
        let windows = vec![
            WindowMove {
                handle: "0x2A".to_owned(),
                bounds: WindowBounds {
                    left: 10,
                    top: 20,
                    width: 800,
                    height: 600,
                },
            },
            WindowMove {
                handle: "0x2B".to_owned(),
                bounds: WindowBounds {
                    left: 810,
                    top: 20,
                    width: 800,
                    height: 600,
                },
            },
        ];

        let payload = handler
            .execute(&Command::MoveWindows {
                windows: windows.clone(),
            })
            .unwrap();

        assert_eq!(mover.invocation_count.load(Ordering::SeqCst), 1);
        assert_eq!(
            payload,
            ResponsePayload::WindowsMoved { movements: windows }
        );
    }
}
