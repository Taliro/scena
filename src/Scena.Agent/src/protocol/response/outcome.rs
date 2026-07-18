use serde::{Deserialize, Serialize};

use super::{ErrorBody, ResponsePayload};

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(tag = "status", rename_all = "snake_case")]
pub enum ResponseOutcome {
    Ok { payload: ResponsePayload },
    Error { error: ErrorBody },
}
