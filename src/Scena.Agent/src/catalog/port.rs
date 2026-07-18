use std::io;

use thiserror::Error;

use super::DesktopSnapshot;

pub trait WindowCatalog: Send + Sync {
    fn snapshot(&self) -> Result<DesktopSnapshot, CatalogError>;
}

#[derive(Debug, Error)]
pub enum CatalogError {
    #[error("the system clock is earlier than the Unix epoch")]
    InvalidSystemClock,

    #[error("Win32 window enumeration failed: {0}")]
    Win32(#[source] io::Error),
}
