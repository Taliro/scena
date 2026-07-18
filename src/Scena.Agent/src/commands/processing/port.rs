use crate::protocol::{RequestEnvelope, ResponseEnvelope};

pub trait CommandProcessor: Send + Sync {
    fn process(&self, request: RequestEnvelope) -> ResponseEnvelope;
}
