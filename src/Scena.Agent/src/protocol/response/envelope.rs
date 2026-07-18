use serde::{Deserialize, Serialize};

use crate::protocol::{PROTOCOL_NAME, PROTOCOL_VERSION};

use super::{ErrorBody, ResponseOutcome, ResponsePayload};

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct ResponseEnvelope {
    pub protocol: String,
    pub version: u16,
    pub request_id: Option<String>,
    #[serde(flatten)]
    pub outcome: ResponseOutcome,
}

impl ResponseEnvelope {
    pub fn success(request_id: String, payload: ResponsePayload) -> Self {
        Self {
            protocol: PROTOCOL_NAME.to_owned(),
            version: PROTOCOL_VERSION,
            request_id: Some(request_id),
            outcome: ResponseOutcome::Ok { payload },
        }
    }

    pub fn error(
        request_id: Option<String>,
        code: impl Into<String>,
        message: impl Into<String>,
    ) -> Self {
        Self {
            protocol: PROTOCOL_NAME.to_owned(),
            version: PROTOCOL_VERSION,
            request_id,
            outcome: ResponseOutcome::Error {
                error: ErrorBody {
                    code: code.into(),
                    message: message.into(),
                },
            },
        }
    }
}
