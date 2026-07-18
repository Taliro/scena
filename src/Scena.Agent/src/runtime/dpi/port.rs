use std::io;

/// Establishes the coordinate system used by every native Scena operation.
pub trait ProcessDpiAwareness: Send + Sync {
    fn initialize(&self) -> io::Result<()>;
}
