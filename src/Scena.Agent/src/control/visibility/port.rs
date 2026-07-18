use crate::control::ControlError;

pub trait WindowVisibility: Send + Sync {
    fn hide(&self, handle: &str) -> Result<(), ControlError>;
}
