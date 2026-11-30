# Script conventions

Run with `bash scripts/name.sh`; executable bits are not required. Each script resolves its own project root, so the terminal working directory does not affect data/model paths. No script changes global tools. Initial package and dataset downloads need internet; normal startup uses local files only. Do not invoke dataset preparation or training on private customer messages without a separate review of consent and data handling.
