use serde::{Deserialize, Serialize};

use crate::catalog::WindowBounds;

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct WindowMove {
    pub handle: String,
    pub bounds: WindowBounds,
}
