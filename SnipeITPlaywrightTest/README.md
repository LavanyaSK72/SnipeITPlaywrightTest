# SnipeIT Playwright Automation Project

This repository contains a Playwright automation script for the SnipeIT demo application.

## Project Overview

- Automation is done using the latest .NET and Playwright versions.
- The script logs in, creates a Macbook Pro 13" asset, checks it out to a random user, verifies it in the asset list, and validates the asset details including the History tab.
- Follows best practices in code structure, testing, and architecture.

## How to Run

1. Clone the repository:
        git clone https://github.com/LavanyaSK72/SnipeITPlaywrightTest.git
        cd SnipeITPlaywrightTest
2. Restore .NET packages:
        dotnet restore
3. Build the project:
        dotnet build
4. Install Playwright browsers (if needed):
        playwright install
5. Run the tests:
        dotnet test

Note: Local binaries and Playwright folders are ignored via .gitignore, so no extra setup is needed.

Author
Lavanya