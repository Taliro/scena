use crate::protocol::{Command, PROTOCOL_VERSION, ResponsePayload};

use super::{CommandFailure, CommandHandler};

pub struct HealthCommandHandler;

impl CommandHandler for HealthCommandHandler {
    fn supports(&self, command: &Command) -> bool {
        command == &Command::Health
    }

    fn execute(&self, _command: &Command) -> Result<ResponsePayload, CommandFailure> {
        Ok(ResponsePayload::Health {
            state: "ready".to_owned(),
            process_id: std::process::id(),
            protocol_version: PROTOCOL_VERSION,
        })
    }
}
