// Brings the card with this id to the middle of the screen. The browser's own scrollIntoView takes the middle of what the
// on-screen keyboard leaves free. That is still open right after a form is saved, so the card would end up near the top.

export function showInTheMiddle(id) {
    const card = document.getElementById(id);
    if (!card)
        return;

    const page = document.documentElement;
    const { top, height } = card.getBoundingClientRect();
    // A card that is too high for that comes right below what covers the top of the page.
    const above = Math.max((page.clientHeight - height) / 2, heightOfBars() + 12);
    scrollTo({ top: top - page.getBoundingClientRect().top - above, behavior: "instant" });
}

/** How high the bars are, together, that stay at the top of the screen while the page scrolls. */
function heightOfBars() {
    return [...document.querySelectorAll(".mud-appbar, .item-toolbar")]
        .filter(bar => ["fixed", "sticky"].includes(getComputedStyle(bar).position))
        .reduce((height, bar) => height + bar.offsetHeight, 0);
}
