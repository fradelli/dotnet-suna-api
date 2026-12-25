# Player profile

How a person reads and changes their own player profile. For anyone who changes the profile or calls it from the web app.

The rules come from [player profile](https://github.com/fradelli/playbook/blob/main/projects/suna/business-rules/player-profile.md).

## Operations

All of them need the access token and use the account of the session. No path or field names another account.

| Operation | Result |
| --- | --- |
| `GET /players/me` | The profile, or `null`, and what it still needs |
| `POST /players/me` | Creates the profile with `displayName`, `mainSportCode`, and `mainSportLevel` |
| `PATCH /players/me` | Changes only the fields that the body has. A `null` field counts as absent |

The three answer with the same body:

```json
{
  "profile": {
    "id": "019b5a3e-7c1d-7000-8000-000000000000",
    "displayName": "Ana",
    "mainSport": { "sportCode": "beach_tennis", "level": null },
    "completion": { "state": "incomplete", "isComplete": false, "missingFields": ["mainSportLevel"] },
    "createdAt": "2026-12-25T12:00:00Z",
    "updatedAt": "2026-12-25T12:30:00Z"
  },
  "completion": { "state": "incomplete", "isComplete": false, "missingFields": ["mainSportLevel"] }
}
```

Without a profile, `profile` is `null`, the state is `missing`, and `missingFields` has the three fields.

## Behavior

- A display name has 2 to 80 characters. The API removes the spaces at its start and end before it counts and saves.
- Another main sport without a level clears the level, because a level belongs to one sport. The profile is then incomplete until the player chooses a level.
- A unique index on the account refuses a second profile, also when two requests arrive at the same time.
- A change locks the row first, so it decides with the values that are saved.

## Errors

| Code | Status | Meaning |
| --- | --- | --- |
| `validation_error` | 400 | A field is outside the rules, or a change has no field |
| `resource_not_found` | 404 | `PATCH` without a profile |
| `conflict` | 409 | `POST` with a profile already saved |

A request without a valid session gets the errors of [Authentication](authentication.md#errors).

## Differences from the NestJS API

| Topic | NestJS | Here |
| --- | --- | --- |
| Main sport changed without a level | Keeps the level of the old sport | Clears the level (SU-BR-016 and SU-BR-018) |
| `mainSport` without a level | `null`, so the saved sport is hidden | The sport, with `level` as `null`, so the onboarding can show it (SU-BR-074) |
| `null` in a field of `PATCH` | 400 | Counts as absent |
| Times | Milliseconds | Microseconds |
| Null character in the name | Passes the validation | 400 with `validation_error` |
| Name and main sport in the database | Can be null | Required |
| Error body | The envelope of the NestJS API | Problem Details, with the same codes |
