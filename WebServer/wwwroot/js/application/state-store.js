export class StateStore {
    #state = Object.freeze({
        view: 'auth',
        viewState: null
    });
    #listeners = new Set();

    get state() {
        return this.#state;
    }


    subscribe(listener) {
        this.#listeners.add(listener); return () => this.#listeners.delete(listener);
    }

    navigate(view, viewState = null) {
        this.#state = Object.freeze({ view, viewState }); this.#notify();
    }

    updateView(patch) {
        this.#state = Object.freeze({
            ...this.#state,
            viewState: {
                ...(this.#state.viewState || {}),
                ...patch
            }
        }); this.#notify();
    }

    #notify() {
        for (const listener of this.#listeners) listener(this.#state);
    }
}