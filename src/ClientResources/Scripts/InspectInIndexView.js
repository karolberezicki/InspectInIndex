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
                this._setButtons("Index", { indexEnabled: true, deleteEnabled: false, refreshEnabled: true });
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
            if (payload && payload.indexed) {
                this._showText(JSON.stringify(payload.document, null, 4));
                this._setButtons("Reindex", { indexEnabled: true, deleteEnabled: true, refreshEnabled: true });
            } else if (payload && payload.excludedByConventions) {
                this._showText("Content is excluded from indexing by conventions.");
                this._setButtons("Index", { indexEnabled: true, deleteEnabled: false, refreshEnabled: true });
            } else {
                this._showText("Content was not found in the index.");
                this._setButtons("Index", { indexEnabled: true, deleteEnabled: false, refreshEnabled: true });
            }
        },

        _renderError: function (error) {
            if (error && error.name === "AbortError") {
                return;
            }

            const status = error && error.status ? ` (HTTP ${error.status})` : "";
            const message = (error && error.message) || "Unknown error";
            this._showText(`An error occurred${status}: ${message}`);
            this._setButtons(null, { indexEnabled: true, deleteEnabled: false, refreshEnabled: true });
        },

        _setButtons: function (indexLabel, state) {
            if (indexLabel) {
                this._indexButton.set("label", indexLabel);
            }
            this._refreshButton.set("disabled", !state.refreshEnabled);
            this._indexButton.set("disabled", !state.indexEnabled);
            this._deleteButton.set("disabled", !state.deleteEnabled);
        },

        _showText: function (text) {
            this.resultNode.textContent = text;
        }
    });
});
