export class ViewRouter {
  constructor(store, views) { this.store = store; this.views = views; }
  render(host) { const state = this.store.state; const view = this.views[state.view]; if (view) host.replaceChildren(view(state.viewState)); }
}