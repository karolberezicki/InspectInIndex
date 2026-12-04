define([
    "dojo/_base/declare",

    "dijit/_WidgetBase",
    "dijit/_TemplatedMixin",
    "dijit/form/Button",

    "epi-cms/_ContentContextMixin",
    "epi-cms/contentediting/StandardToolbar",

    "inspectinindex/InspectInIndexApi"
], function (
    declare,

    _WidgetBase,
    _TemplatedMixin,
    Button,

    _ContentContextMixin,
    StandardToolbar,

    api
) {

    // Error codes from the server that a retry can't fix: the content is gone, the request
    // names no valid content, or the user lacks access to it.
    const FINAL_ERROR_CODES = new Set(["accessDenied", "contentNotFound", "invalidId", "invalidLanguage"]);

    const NO_CHANGE_ACCESS = "You need publish access to this content to index or delete it.";

    return declare([_WidgetBase, _TemplatedMixin, _ContentContextMixin], {
        templateString:
            '<div class="iii-inspectindexview">' +
                '<div class="epi-localToolbar epi-viewHeaderContainer" data-dojo-attach-point="toolbarArea"></div>' +
                '<div class="iii-findcontentView">' +
                    '<div class="iii-ButtonRow">' +
                        '<span data-dojo-attach-point="refreshButtonNode"></span>' +
                        ' ' +
                        '<span data-dojo-attach-point="indexButtonNode"></span>' +
                        ' ' +
                        '<span data-dojo-attach-point="deleteButtonNode"></span>' +
                    '</div>' +
                    '<pre data-dojo-attach-point="resultNode">Loading...</pre>' +
                '</div>' +
            '</div>',

        toolbar: null,

        _context: null,
        // False once the server says the user lacks publish access to the content, which keeps
        // Index and Delete disabled. Null until the first response for the current content.
        _canChange: null,
        _abortController: null,
        _refreshButton: null,
        _indexButton: null,
        _deleteButton: null,

        postCreate: function () {
            this.inherited(arguments);

            this.toolbar = new StandardToolbar();
            this.toolbar.placeAt(this.toolbarArea, "first");

            this._refreshButton = new Button({
                label: "Refresh",
                disabled: true,
                iconClass: "epi-iconReload",
                onClick: () => this._load()
            });
            this._refreshButton.placeAt(this.refreshButtonNode);

            this._indexButton = new Button({
                label: "Index",
                disabled: true,
                class: "epi-primary",
                iconClass: "epi-iconReload epi-icon--inverted",
                onClick: () => this._reindex()
            });
            this._indexButton.placeAt(this.indexButtonNode);

            this._deleteButton = new Button({
                label: "Delete",
                disabled: true,
                class: "epi-danger",
                iconClass: "epi-iconTrash epi-icon--inverted",
                onClick: () => this._deleteFromIndex()
            });
            this._deleteButton.placeAt(this.deleteButtonNode);

            this.own(this.toolbar, this._refreshButton, this._indexButton, this._deleteButton);
        },

        updateView: function (data, context) {
            this.toolbar.update({
                currentContext: context,
                viewConfigurations: {
                    availableViews: data.availableViews,
                    viewName: data.viewName
                }
            });

            this._context = {
                id: context.id,
                language: (context.languageContext && context.languageContext.preferredLanguage) || null
            };
            this._canChange = null;

            this._load();
        },

        destroy: function () {
            if (this._abortController) {
                this._abortController.abort();
            }
            this.inherited(arguments);
        },

        _load: async function () {
            const signal = this._beginOperation();
            try {
                const payload = await api.getDocument(this._context.id, this._context.language, signal);
                this._renderDocumentState(payload);
            } catch (error) {
                this._renderError(error);
            }
        },

        _reindex: async function () {
            const signal = this._beginOperation();
            try {
                const payload = await api.reindex(this._context.id, this._context.language, signal);
                this._renderDocumentState(payload);
            } catch (error) {
                this._renderError(error);
            }
        },

        _deleteFromIndex: async function () {
            const signal = this._beginOperation();
            try {
                await api.removeFromIndex(this._context.id, this._context.language, signal);
                this._showText("Deleted from index.");
                this._setReadyButtons("Index", false);
            } catch (error) {
                this._renderError(error);
            }
        },

        // Aborts any in-flight request (its handlers bail out on AbortError, so a stale
        // response can never overwrite the state of a newer one) and enters the loading state.
        _beginOperation: function () {
            if (this._abortController) {
                this._abortController.abort();
            }
            this._abortController = new AbortController();

            this._setButtons(null, { indexEnabled: false, deleteEnabled: false, refreshEnabled: false });
            this._showText("Loading...");

            return this._abortController.signal;
        },

        _renderDocumentState: function (payload) {
            // Only the document read reports canChange; Reindex responses keep what it said.
            if (payload && typeof payload.canChange === "boolean") {
                this._canChange = payload.canChange;
            }

            if (payload && payload.indexed) {
                this._showText(JSON.stringify(payload.document, null, 4));
                this._setReadyButtons("Reindex", true);
            } else if (payload && payload.excludedByConventions) {
                this._showText("Content is excluded from indexing by conventions.");
                this._setReadyButtons("Index", false);
            } else {
                this._showText("Content was not found in the index.");
                this._setReadyButtons("Index", false);
            }
        },

        _renderError: function (error) {
            if (error && error.name === "AbortError") {
                return;
            }

            if (error && FINAL_ERROR_CODES.has(error.code)) {
                // An expected state, not a failure: show the server's message as is, and leave
                // only Refresh enabled.
                if (error.code === "accessDenied") {
                    this._canChange = false;
                }
                this._showText(error.message);
                this._setButtons(null, { indexEnabled: false, deleteEnabled: false, refreshEnabled: true });
                return;
            }

            const status = error && error.status ? ` (HTTP ${error.status})` : "";
            const message = (error && error.message) || "Unknown error";
            this._showText(`An error occurred${status}: ${message}`);
            // Let the user retry indexing after a failed call, if they may index at all.
            this._setButtons(null, { indexEnabled: this._canChange !== false, deleteEnabled: false, refreshEnabled: true });
        },

        // The idle state after a response: Refresh always works; Index, and Delete when the
        // document is in the index, only for users who may change the index for this content.
        _setReadyButtons: function (indexLabel, indexed) {
            const canChange = this._canChange !== false;
            this._setButtons(indexLabel, { indexEnabled: canChange, deleteEnabled: canChange && indexed, refreshEnabled: true });
        },

        _setButtons: function (indexLabel, state) {
            if (indexLabel) {
                this._indexButton.set("label", indexLabel);
            }
            this._refreshButton.set("disabled", !state.refreshEnabled);
            this._indexButton.set("disabled", !state.indexEnabled);
            this._deleteButton.set("disabled", !state.deleteEnabled);

            const title = this._canChange === false ? NO_CHANGE_ACCESS : "";
            this._indexButton.domNode.title = title;
            this._deleteButton.domNode.title = title;
        },

        _showText: function (text) {
            this.resultNode.textContent = text;
        }
    });
});
