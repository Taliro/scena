use serde::{Deserialize, Serialize};

use super::WindowBounds;

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct MonitorSnapshot {
    pub id: String,
    pub device_name: String,
    pub bounds: WindowBounds,
    pub work_area: WindowBounds,
    pub is_primary: bool,
}
