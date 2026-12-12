# HaSpMan

HaSpMan is a software solution to managing members and accounting/bookkeeping of financial records.

## Running locally

**Prerequisites**:

- .NET 6.0 SDK
- Docker

Start the included [`docker-compose.dev.yaml`](./docker-compose.dev.yaml) using the following command (run it in the root of this repository)

```powershell
docker compose -f docker-compose.dev.yaml up -d
```

This will start a local MSSQL database container, as well as a Keycloak container.
SQL Server data is stored in the Docker-managed `mssql-data-v2` volume, so it survives container recreation. A one-shot helper sets the volume directory ownership to the SQL Server container's non-root user before the database starts. Changing from the old `.dev/mssql/data` bind mount or from an ephemeral container does not migrate existing database files into this volume; back up and restore any data you need before recreating SQL Server with this configuration. `docker compose down -v` removes the named volume and permanently deletes its database data.

The Keycloak container must be configured for use the first time you run it:

1. Go to [http://localhost:5202/auth](http://localhost:5202/auth)
2. Log in to the Keycloak admin console with `admin:admin`. This is the Keycloak administrator account, not a user account for signing in to HaSpMan.
3. Go to the `DevRealm` by selecting it from the realm drop down in the upper left area, then go to **Clients**
4. Select the `haspman` client, then go to the **Credentials** tab
5. Copy the guid noted under **Secret** to your clipboard
6. Run the following command in the [Web](./Web) subfolder of this repository:
   ```powershell
   dotnet user-secrets set "Oidc:ClientSecret" "<guid>"
   ```

The `Oidc:ClientSecret` user secret must match the current secret of the `haspman` client in `DevRealm`. If your Keycloak data is persisted from an earlier run, the realm and client may already exist with a different secret; retrieve the current value from **Credentials** (or update the client there) and set the user secret again. Do not use the Keycloak administrator password as the HaSpMan client secret. The app will fail at startup with a configuration message if `Oidc:ClientSecret` is missing or blank.

To sign in to HaSpMan, use a user account in `DevRealm`; the admin console account is only for managing Keycloak.

The checked-in `DevRealm.json` export defines the `Administrator` realm role and configures the `haspman` client to include realm roles in the ID token as `role` claims. It does not grant this role to any user. Assign `Administrator` only to trusted users who should have full access to HaSpMan.

Keycloak imports the realm configuration when creating a realm; an existing persisted realm is not automatically updated. For an existing `DevRealm`, create the `Administrator` role under **Realm roles**, and add a client protocol mapper to `haspman` using **User Realm Role** with token claim name `role`, multivalued enabled, and **Add to ID token** enabled. Then open **Users**, select the trusted user, and assign `Administrator` under **Role mapping**. Sign out of HaSpMan and sign in again so the new ID token and application cookie contain the role.

You have now configured everything necessary to run the project locally.

Run `dotnet watch run` in the [Web](./Web) subfolder to start debugging the project. The `dotnet watch` command will watch for any changed files, and rebuild/reload the web application right away.
