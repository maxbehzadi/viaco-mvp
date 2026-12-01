Rule: After all tests for CURRENT_TASK_ID pass:

Run dotnet test and npm test (if applicable) to confirm zero regressions.

Update .agent/STATUS.md: check off the task, record created/modified file paths, and set CURRENT_TASK_ID to the next task in sequence.

Stage and commit changes with message feat(TXXX): <short description>.