# Database failures

A server failure alone cannot prove a database outage. Inspect sanitized SQLSTATE values. PostgreSQL class 08 indicates connection exceptions, class 23 integrity constraints and class 40 transaction rollback. Compare pool utilization and dependency timing.

Source: https://www.postgresql.org/docs/current/errcodes-appendix.html
