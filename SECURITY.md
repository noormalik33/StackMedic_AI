# Security reporting

Contact Noor Malik through an established private channel. Use GitHub private vulnerability reporting if available. Keep incident details out of public issues and discussions.

Include the affected commit, platform, expected boundary and observed impact. Use synthetic records and redacted evidence. Never send a live token, database export, signing key, user profile or private endpoint.

## Operating safeguards

- Keep Supabase, JWT and Gemini values in API User Secrets for development or protected runtime configuration for deployment. Keep the populated Compose environment file local.
- Use HTTPS and controlled test destinations. Review Knowledge Base content and diagnostic evidence before sharing it with a model.
- If a credential enters version control, pause publication, revoke or rotate it with the provider and notify the maintainer privately. Coordinate any history remediation separately.

The [testing report](docs/TESTING_REPORT.md) records the scope and limits of prior verification.
