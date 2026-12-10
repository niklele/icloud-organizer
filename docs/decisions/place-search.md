# Decision: Place Search Service

## Decision

The app uses Photon for place search. Google Geocoding and Places is the fallback if Photon's results prove too weak.

## Reasons

The app writes the coordinates of each search result into photo files and keeps them forever. So the deciding question for each service is whether its terms allow that.

Photon serves OpenStreetMap data, which may be stored in files with attribution. That data finds the city-level locations that the product spec needs. Photon also searches as the user types, which speeds up tagging a roll, where every frame needs a location. It is free and needs no account.

Photon's risk is its public instance, which asks for fair use, throttles heavy use, and guarantees no availability. Core reaches the service through `IPlaceSearch`, so a switch to another service changes one class and the settings.

Google is the fallback because its results are the best, including for small businesses. Its terms allow storing coordinates to associate them with a photograph. It needs a Google Cloud billing account and an API key, and the key would live in the local settings file, never in the repo. A map in a later version would have to be a Google map.

## Alternatives Considered

| Service | Storing coordinates in files | Cost and account | Search as you type | Results |
|---|---|---|---|---|
| Photon | Allowed. OpenStreetMap data is under the ODbL, which requires attribution. | Free, with no account. The public instance asks for fair use and guarantees no availability. | Allowed, and the service is built for it | Good for cities and well-known places. Weaker for small businesses. |
| Google Geocoding and Places | Allowed. The service terms permit caching coordinates indefinitely to associate them with a photograph. | Needs a billing account and an API key | Allowed, through Places Autocomplete | The best, including small businesses |
| Nominatim | Allowed, with the same OpenStreetMap terms as Photon | Free, with no account | Forbidden by the usage policy | The same as Photon, because the data is the same |
| Mapbox Geocoding | Allowed only through permanent geocoding, which has no free tier | Needs a paid account and an API key | Allowed | Good |

- **Nominatim** was ruled out, because it has the same data as Photon but forbids search as you type.
- **Mapbox** was ruled out, because storing its results requires its paid tier.
