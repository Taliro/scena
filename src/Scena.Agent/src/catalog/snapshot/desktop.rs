use serde::{Deserialize, Serialize};

use super::{MonitorSnapshot, WindowSnapshot};

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct DesktopSnapshot {
    pub captured_at_unix_ms: u64,
    pub monitors: Vec<MonitorSnapshot>,
    pub windows: Vec<WindowSnapshot>,
}
