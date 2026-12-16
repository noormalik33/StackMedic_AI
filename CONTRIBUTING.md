# Contributing to StackMedicAI

For authorized collaborators, start from main and use a short-lived branch for one change. Follow the [setup guide](README.md#setup) with a disposable development database and controlled HTTP targets.

- Keep business rules in Application and Domain. Implement integrations in Infrastructure. Keep platform-specific storage behind shared interfaces.
- For changes to protected resources, cover anonymous access, a different project owner and the intended role. For UI changes, check both themes and a narrow viewport.
- Review staged paths and diffs before committing. Exclude credentials, local backups, device data, test output and screenshots of real accounts.
- In the pull request, explain the scenario, list affected projects and report checks actually performed. Label fixture screenshots and list deferred checks separately. Document any migration impact and recovery plan.

Report sensitive findings through the [private reporting process](SECURITY.md).
