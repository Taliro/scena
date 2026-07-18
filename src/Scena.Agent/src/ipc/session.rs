use std::io::{self, BufRead, BufReader, Write};
use std::sync::Arc;

use crate::commands::CommandProcessor;
use crate::protocol::{ProtocolCodec, ResponseEnvelope};

use super::connection::NamedPipeConnection;

const DEFAULT_MAX_FRAME_SIZE: usize = 1024 * 1024;

pub struct PipeSession {
    codec: Arc<dyn ProtocolCodec>,
    processor: Arc<dyn CommandProcessor>,
    max_frame_size: usize,
}

impl PipeSession {
    pub fn new(codec: Arc<dyn ProtocolCodec>, processor: Arc<dyn CommandProcessor>) -> Self {
        Self {
            codec,
            processor,
            max_frame_size: DEFAULT_MAX_FRAME_SIZE,
        }
    }

    pub(super) fn serve(&self, mut connection: NamedPipeConnection) -> io::Result<()> {
        let mut reader = BufReader::new(connection.file_mut());

        while let Some(frame) = read_frame(&mut reader, self.max_frame_size)? {
            let encoded = self.respond_to(&frame)?;
            reader.get_mut().write_all(&encoded)?;
            reader.get_mut().flush()?;
        }

        Ok(())
    }

    fn respond_to(&self, frame: &[u8]) -> io::Result<Vec<u8>> {
        let response = match self.codec.decode_request(frame) {
            Ok(request) => self.processor.process(request),
            Err(error) => ResponseEnvelope::error(
                None,
                "malformed_request",
                format!("request could not be decoded: {error}"),
            ),
        };

        self.codec
            .encode_response(&response)
            .map_err(|error| io::Error::new(io::ErrorKind::InvalidData, error))
    }
}

fn read_frame<R: BufRead>(reader: &mut R, max_size: usize) -> io::Result<Option<Vec<u8>>> {
    let mut frame = Vec::new();

    loop {
        let buffer = reader.fill_buf()?;
        if buffer.is_empty() {
            return if frame.is_empty() {
                Ok(None)
            } else {
                Ok(Some(frame))
            };
        }

        if let Some(line_end) = buffer.iter().position(|byte| *byte == b'\n') {
            ensure_frame_size(frame.len(), line_end, max_size)?;
            frame.extend_from_slice(&buffer[..line_end]);
            reader.consume(line_end + 1);
            return Ok(Some(frame));
        }

        ensure_frame_size(frame.len(), buffer.len(), max_size)?;
        frame.extend_from_slice(buffer);
        let consumed = buffer.len();
        reader.consume(consumed);
    }
}

fn ensure_frame_size(current: usize, additional: usize, maximum: usize) -> io::Result<()> {
    if current.saturating_add(additional) > maximum {
        Err(io::Error::new(
            io::ErrorKind::InvalidData,
            format!("JSONL frame exceeds the {maximum}-byte limit"),
        ))
    } else {
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use std::io::Cursor;
    use std::sync::atomic::{AtomicUsize, Ordering};

    use super::*;
    use crate::protocol::{
        Command, PROTOCOL_NAME, PROTOCOL_VERSION, ProtocolCodecError, RequestEnvelope,
        ResponsePayload,
    };

    struct RecordingCodec {
        decode_calls: AtomicUsize,
        encode_calls: AtomicUsize,
    }

    impl ProtocolCodec for RecordingCodec {
        fn decode_request(&self, _frame: &[u8]) -> Result<RequestEnvelope, ProtocolCodecError> {
            self.decode_calls.fetch_add(1, Ordering::Relaxed);
            Ok(RequestEnvelope {
                protocol: PROTOCOL_NAME.to_owned(),
                version: PROTOCOL_VERSION,
                request_id: "injected-request".to_owned(),
                command: Command::Health,
            })
        }

        fn encode_response(
            &self,
            response: &ResponseEnvelope,
        ) -> Result<Vec<u8>, ProtocolCodecError> {
            self.encode_calls.fetch_add(1, Ordering::Relaxed);
            assert_eq!(response.request_id.as_deref(), Some("injected-request"));
            Ok(b"injected-response\n".to_vec())
        }
    }

    struct RecordingProcessor {
        calls: AtomicUsize,
    }

    impl CommandProcessor for RecordingProcessor {
        fn process(&self, request: RequestEnvelope) -> ResponseEnvelope {
            self.calls.fetch_add(1, Ordering::Relaxed);
            ResponseEnvelope::success(
                request.request_id,
                ResponsePayload::Health {
                    state: "ready".to_owned(),
                    process_id: 42,
                    protocol_version: PROTOCOL_VERSION,
                },
            )
        }
    }

    #[test]
    fn reads_consecutive_jsonl_frames() {
        let mut reader = BufReader::new(Cursor::new(b"one\ntwo\n"));

        assert_eq!(read_frame(&mut reader, 8).unwrap(), Some(b"one".to_vec()));
        assert_eq!(read_frame(&mut reader, 8).unwrap(), Some(b"two".to_vec()));
        assert_eq!(read_frame(&mut reader, 8).unwrap(), None);
    }

    #[test]
    fn rejects_an_oversized_frame_without_allocating_it_all() {
        let mut reader = BufReader::new(Cursor::new(b"12345\n"));

        let error = read_frame(&mut reader, 4).unwrap_err();

        assert_eq!(error.kind(), io::ErrorKind::InvalidData);
    }

    #[test]
    fn delegates_a_frame_to_the_injected_codec_and_processor() {
        let codec = Arc::new(RecordingCodec {
            decode_calls: AtomicUsize::new(0),
            encode_calls: AtomicUsize::new(0),
        });
        let processor = Arc::new(RecordingProcessor {
            calls: AtomicUsize::new(0),
        });
        let session = PipeSession::new(codec.clone(), processor.clone());

        let response = session.respond_to(b"opaque-frame").unwrap();

        assert_eq!(response, b"injected-response\n");
        assert_eq!(codec.decode_calls.load(Ordering::Relaxed), 1);
        assert_eq!(codec.encode_calls.load(Ordering::Relaxed), 1);
        assert_eq!(processor.calls.load(Ordering::Relaxed), 1);
    }
}
