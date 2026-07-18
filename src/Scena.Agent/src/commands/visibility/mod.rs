use std::sync::Arc;

use crate::control::WindowVisibility;
use crate::protocol::{Command, ResponsePayload};

use super::{CommandFailure, CommandHandler};

pub struct HideWindowCommandHandler {
    visibility: Arc<dyn WindowVisibility>,
}

impl HideWindowCommandHandler {
    pub fn new(visibility: Arc<dyn WindowVisibility>) -> Self {
        Self { visibility }
    }
}

impl CommandHandler for HideWindowCommandHandler {
    fn supports(&self, command: &Command) -> bool {
        matches!(command, Command::HideWindow { .. })
    }

    fn execute(&self, command: &Command) -> Result<ResponsePayload, CommandFailure> {
        let Command::HideWindow { handle } = command else {
            return Err(CommandFailure::new(
                "invalid_command",
                "hide handler received another command",
            ));
        };

        self.visibility
            .hide(handle)
            .map_err(|error| CommandFailure::new("visibility_failed", error.to_string()))?;

        Ok(ResponsePayload::Hidden {
            handle: handle.clone(),
        })
    }
}

#[cfg(test)]
mod tests {
    use crate::control::ControlError;

    use super::*;

    struct StubVisibility;

    impl WindowVisibility for StubVisibility {
        fn hide(&self, handle: &str) -> Result<(), ControlError> {
            assert_eq!(handle, "0x2A");
            Ok(())
        }
    }

    #[test]
    fn hides_the_requested_window() {
        let handler = HideWindowCommandHandler::new(Arc::new(StubVisibility));

        let payload = handler
            .execute(&Command::HideWindow {
                handle: "0x2A".to_owned(),
            })
            .unwrap();

        assert_eq!(
            payload,
            ResponsePayload::Hidden {
                handle: "0x2A".to_owned(),
            }
        );
    }
}
