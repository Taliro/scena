use crate::catalog::WindowBounds;
use crate::control::ControlError;

pub trait WindowMover: Send + Sync {
    fn move_window(&self, handle: &str, bounds: WindowBounds) -> Result<(), ControlError>;
}
