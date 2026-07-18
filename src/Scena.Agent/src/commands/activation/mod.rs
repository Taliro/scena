use std::sync::Arc;

use crate::control::WindowActivator;
use crate::protocol::{Command, ResponsePayload};

use super::{CommandFailure, CommandHandler};

pub struct ActivateWindowCommandHandler {
    activator: Arc<dyn WindowActivator>,
}

impl ActivateWindowCommandHandler {
    pub fn new(activator: Arc<dyn WindowActivator>) -> Self {
        Self { activator }
    }
}

impl CommandHandler for ActivateWindowCommandHandler {
    fn supports(&self, command: &Command) -> bool {
        matches!(command, Command::ActivateWindow { .. })
    }

    fn execute(&self, command: &Command) -> Result<ResponsePayload, CommandFailure> {
        let Command::ActivateWindow { handle } = command else {
            return Err(CommandFailure::new(
                "invalid_command",
                "activate handler received another command",
            ));
        };

        let previous_handle = self
            .activator
            .activate(handle)
            .map_err(|error| CommandFailure::new("activation_failed", error.to_string()))?;

        Ok(ResponsePayload::Activated {
            handle: handle.clone(),
            previous_handle,
        })
    }
}

#[cfg(test)]
mod tests {
    use crate::control::ControlError;

    use super::*;

    struct StubController;

    impl WindowActivator for StubController {
        fn activate(&self, handle: &str) -> Result<Option<String>, ControlError> {
            if handle == "0x2A" {
                Ok(Some("0x10".to_owned()))
            } else {
                Err(ControlError::WindowNotFound(handle.to_owned()))
            }
        }
    }

    #[test]
    fn activates_the_requested_window() {
        let handler = ActivateWindowCommandHandler::new(Arc::new(StubController));

        let payload = handler
            .execute(&Command::ActivateWindow {
                handle: "0x2A".to_owned(),
            })
            .unwrap();

        assert_eq!(
            payload,
            ResponsePayload::Activated {
                handle: "0x2A".to_owned(),
                previous_handle: Some("0x10".to_owned()),
            }
        );
    }
}
