# API integration

This folder holds the HTTP client the screens call and the manual integration around it.

- `generated/`: services and models. Each method sets the URL, the parameters and the response type.
- `config/`: API root URL and client setup.
- `interceptors/`: common HTTP behavior such as headers and bearer token support.
- `services/`: thin manual wrappers when a screen needs a stable frontend-facing abstraction.
