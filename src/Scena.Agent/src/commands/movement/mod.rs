mod batch;

use std::sync::Arc;

use crate::control::WindowMover;
use crate::protocol::{Command, ResponsePayload};

use super::{CommandFailure, CommandHandler};

pub use batch::MoveWindowsCommandHandler;

pub struct MoveWindowCommandHandler {
    mover: Arc<dyn WindowMover>,
}

impl MoveWindowCommandHandler {
    pub fn new(mover: Arc<dyn WindowMover>) -> Self {
        Self { mover }
    }
}

impl CommandHandler for MoveWindowCommandHandler {
    fn supports(&self, command: &Command) -> bool {
        matches!(command, Command::MoveWindow { .. })
    }

    fn execute(&self, command: &Command) -> Result<ResponsePayload, CommandFailure> {
        let Command::MoveWindow { handle, bounds } = command else {
            return Err(CommandFailure::new(
                "invalid_command",
                "move handler received another command",
            ));
        };

        self.mover
            .move_window(handle, *bounds)
            .map_err(|error| CommandFailure::new("move_failed", error.to_string()))?;

        Ok(ResponsePayload::Moved {
            handle: handle.clone(),
            bounds: *bounds,
        })
    }
}

#[cfg(test)]
mod tests {
    use crate::catalog::WindowBounds;
    use crate::control::ControlError;

    use super::*;

    struct StubMover;

    impl WindowMover for StubMover {
        fn move_window(&self, handle: &str, bounds: WindowBounds) -> Result<(), ControlError> {
            assert_eq!(handle, "0x2A");
            assert_eq!(bounds.width, 800);
            Ok(())
        }
    }

    #[test]
    fn moves_the_requested_window_to_typed_bounds() {
        let handler = MoveWindowCommandHandler::new(Arc::new(StubMover));
        let bounds = WindowBounds {
            left: 10,
            top: 20,
            width: 800,
            height: 600,
        };

        let payload = handler
            .execute(&Command::MoveWindow {
                handle: "0x2A".to_owned(),
                bounds,
            })
            .unwrap();

        assert_eq!(
            payload,
            ResponsePayload::Moved {
                handle: "0x2A".to_owned(),
                bounds,
            }
        );
    }
}
