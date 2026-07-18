use crate::control::ControlError;

pub trait WindowActivator: Send + Sync {
    fn activate(&self, handle: &str) -> Result<Option<String>, ControlError>;
}
