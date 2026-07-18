use crate::protocol::{Command, ResponsePayload};

pub trait CommandHandler: Send + Sync {
    fn supports(&self, command: &Command) -> bool;
    fn execute(&self, command: &Command) -> Result<ResponsePayload, CommandFailure>;
}

#[derive(Debug)]
pub struct CommandFailure {
    pub code: &'static str,
    pub message: String,
}

impl CommandFailure {
    pub fn new(code: &'static str, message: impl Into<String>) -> Self {
        Self {
            code,
            message: message.into(),
        }
    }
}
