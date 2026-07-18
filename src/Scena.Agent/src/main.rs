fn main() {
    if let Err(error) = scena_agent::bootstrap::run() {
        eprintln!("Scena Agent stopped: {error}");
        std::process::exit(1);
    }
}
