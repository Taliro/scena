use crate::control::{ControlError, WindowMove};

pub trait WindowBatchMover: Send + Sync {
    fn move_windows(&self, windows: &[WindowMove]) -> Result<(), ControlError>;
}
