use crate::protocol::{
    Command, PROTOCOL_NAME, PROTOCOL_VERSION, RequestEnvelope, ResponseEnvelope,
};

use super::CommandProcessor;
use crate::commands::CommandHandler;

pub struct CommandDispatcher {
    handlers: Vec<Box<dyn CommandHandler>>,
}

impl CommandDispatcher {
    pub fn new(handlers: Vec<Box<dyn CommandHandler>>) -> Self {
        Self { handlers }
    }
}

impl CommandProcessor for CommandDispatcher {
    fn process(&self, request: RequestEnvelope) -> ResponseEnvelope {
        if request.protocol != PROTOCOL_NAME {
            return ResponseEnvelope::error(
                Some(request.request_id),
                "invalid_protocol",
                format!("expected protocol '{PROTOCOL_NAME}'"),
            );
        }

        if request.version != PROTOCOL_VERSION {
            return ResponseEnvelope::error(
                Some(request.request_id),
                "unsupported_version",
                format!(
                    "protocol version {} is unsupported; expected {PROTOCOL_VERSION}",
                    request.version
                ),
            );
        }

        if request.command == Command::Unsupported {
            return ResponseEnvelope::error(
                Some(request.request_id),
                "unsupported_command",
                "the requested command is not supported",
            );
        }

        let Some(handler) = self
            .handlers
            .iter()
            .find(|handler| handler.supports(&request.command))
        else {
            return ResponseEnvelope::error(
                Some(request.request_id),
                "handler_not_registered",
                "no command handler is registered",
            );
        };

        match handler.execute(&request.command) {
            Ok(payload) => ResponseEnvelope::success(request.request_id, payload),
            Err(error) => {
                ResponseEnvelope::error(Some(request.request_id), error.code, error.message)
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use crate::commands::HealthCommandHandler;
    use crate::protocol::{ResponseOutcome, ResponsePayload};

    use super::*;

    fn processor() -> CommandDispatcher {
        CommandDispatcher::new(vec![Box::new(HealthCommandHandler)])
    }

    #[test]
    fn dispatches_health_and_preserves_the_request_id() {
        let response = processor().process(RequestEnvelope {
            protocol: PROTOCOL_NAME.to_owned(),
            version: PROTOCOL_VERSION,
            request_id: "request-7".to_owned(),
            command: Command::Health,
        });

        assert_eq!(response.request_id.as_deref(), Some("request-7"));
        assert!(matches!(
            response.outcome,
            ResponseOutcome::Ok {
                payload: ResponsePayload::Health { .. }
            }
        ));
    }

    #[test]
    fn rejects_an_unsupported_version_before_dispatch() {
        let response = processor().process(RequestEnvelope {
            protocol: PROTOCOL_NAME.to_owned(),
            version: 99,
            request_id: "request-8".to_owned(),
            command: Command::Health,
        });

        let ResponseOutcome::Error { error } = response.outcome else {
            panic!("expected an error response");
        };
        assert_eq!(error.code, "unsupported_version");
    }
}
