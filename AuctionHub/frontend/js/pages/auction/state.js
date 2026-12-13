// Shared mutable state for the auction detail page.
export const auctionState = {
  id: new URLSearchParams(window.location.search).get('id'),
  auction: null,
  loadSeq: 0
};
