define([
    "epi/routes",
    "epi/shell/applicationSettings"
], function (
    routes,
    applicationSettings
) {

    const MODULE_AREA = "Krlbr.InspectInIndex";
    const CONTROLLER = "InspectInIndex";

    function actionUrl(action, query) {
        // Query parameters are appended by this module (URL-encoded); anything the route
        // resolver may have tacked on, plus the trailing slash from the {id} default, is dropped.
        const path = routes
            .getActionPath({ moduleArea: MODULE_AREA, controller: CONTROLLER, action: action })
            .split("?")[0]
            .replace(/\/+$/, "");

        const params = new URLSearchParams();
        Object.entries(query || {}).forEach(([key, value]) => {
            if (value !== null && value !== undefined && value !== "") {
                params.append(key, value);
            }
        });

        const queryString = params.toString();
        return queryString ? `${path}?${queryString}` : path;
    }

    function antiforgeryHeader() {
        // Same token source as epi/shell/XhrWrapper: the hidden input rendered by the shell layout.
        const tokenField = document.getElementsByName(applicationSettings.antiforgeryTokenFieldName)[0];
        if (!tokenField || !tokenField.value) {
            return {};
        }
        return { [applicationSettings.antiforgeryTokenHeaderName]: tokenField.value };
    }

    async function request(action, options) {
        const { method = "GET", query, body, signal } = options || {};

        const headers = { Accept: "application/json" };
        if (method !== "GET") {
            Object.assign(headers, antiforgeryHeader());
        }
        if (body) {
            headers["Content-Type"] = "application/json";
        }

        const response = await fetch(actionUrl(action, query), {
            method: method,
            headers: headers,
            body: body ? JSON.stringify(body) : undefined,
            credentials: "same-origin",
            cache: "no-store",
            signal: signal
        });

        let payload = null;
        try {
            payload = await response.json();
        } catch (parseError) {
            if (parseError.name === "AbortError") {
                throw parseError;
            }
            payload = null;
        }

        if (!response.ok) {
            const error = new Error(
                (payload && (payload.message || payload.error)) ||
                `The server responded with HTTP ${response.status}.`
            );
            error.status = response.status;
            error.code = payload ? payload.error : undefined;
            error.results = payload ? payload.results : undefined;
            throw error;
        }

        return payload;
    }

    return {
        // Resolves with the document envelope: { indexed, canChange, indexId, typeName, version?, document? }.
        // canChange is false when the user lacks the publish access that Reindex and Delete need.
        getDocument: function (id, language, signal) {
            return request("document", { query: { id: id, language: language }, signal: signal });
        },

        // Re-indexes the content and resolves with the fresh, server-verified document envelope.
        reindex: function (id, language, signal) {
            return request("reindex", { method: "POST", body: { id: id, language: language }, signal: signal });
        },

        // Deletes the document and resolves once the server has verified it is gone.
        removeFromIndex: function (id, language, signal) {
            return request("document", { method: "DELETE", query: { id: id, language: language }, signal: signal });
        }
    };
});
