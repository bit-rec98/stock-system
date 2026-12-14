#!/bin/sh
# Creates the application role and database. The postgres image runs this once, when the data volume is empty.
# The role owns only its own database (needed for the EF migrations) and is not a superuser.
set -eu

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres -v app_password="$APP_DB_PASSWORD" <<'SQL'
CREATE ROLE stock_app LOGIN PASSWORD :'app_password';
CREATE DATABASE stock_system OWNER stock_app;
SQL
