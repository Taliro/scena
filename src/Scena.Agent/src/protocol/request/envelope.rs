use serde::Deserialize;

use super::Command;

#[derive(Debug, Deserialize)]
pub struct RequestEnvelope {
    pub protocol: String,
    pub version: u16,
    pub request_id: String,
    pub command: Command,
}
