window.addEventListener("DOMContentLoaded", () => {
    const swaggerUiBundle = window.SwaggerUIBundle;
    if (!swaggerUiBundle) {
        throw new Error("Swagger UI bundle was not loaded before OAuth setup.");
    }

    window.SwaggerUIBundle = new Proxy(swaggerUiBundle, {
        apply(target, thisArg, args) {
            const [config] = args;
            if (!config) {
                throw new Error("Swagger UI configuration was not provided.");
            }

            const ui = Reflect.apply(target, thisArg, [{
                ...config,
                url: new URL("../swagger.json", window.location.href).href,
                oauth2RedirectUrl: new URL("../oauth2-redirect.html", window.location.href).href
            }]);

            ui.initOAuth({
                clientId: "e4e60f32-0a4b-4584-80d2-a7057a8d1ab6",
                scopes: ["api://dbca7872-1570-4e0b-82a0-4cf3fe57e1bc/access_as_user"],
                additionalQueryStringParams: { prompt: "login" },
                usePkceWithAuthorizationCodeGrant: true
            });

            return ui;
        }
    });
}, { once: true });
