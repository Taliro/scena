use serde::{Deserialize, Serialize};

use super::WindowBounds;

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct WindowSnapshot {
    pub handle: String,
    pub process_id: u32,
    pub executable_path: String,
    pub title: String,
    pub class_name: String,
    pub bounds: WindowBounds,
    pub is_visible: bool,
}
