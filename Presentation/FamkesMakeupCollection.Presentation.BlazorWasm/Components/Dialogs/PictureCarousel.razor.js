// Shows the pictures of a carousel one at a time. They lie next to each other in a track the browser scrolls and snaps, so
// swiping feels like it does everywhere else on the device; this adds the steps, and tells .NET which picture is in view.

export function start(carousel, index, focus, dotNet) {
    const track = carousel.querySelector(".picture-track");
    const count = () => track.children.length;
    const width = () => track.scrollWidth / count();
    const scrollTo = (index, behavior) => track.scrollTo({ left: index * width(), behavior });

    let shown = index;
    // Where a step is scrolling to. The pictures it passes on the way don't count as shown.
    let target = null;

    function show(index) {
        if (index === shown)
            return;
        shown = index;
        dotNet.invokeMethodAsync("OnShown", index);
    }

    function step(by) {
        const next = (shown + by + count()) % count();
        const smooth = Math.abs(next - shown) === 1 && !matchMedia("(prefers-reduced-motion: reduce)").matches;
        target = next;
        show(next);
        scrollTo(next, smooth ? "smooth" : "instant");
    }

    track.addEventListener("scroll", () => {
        if (target !== null && Math.abs(track.scrollLeft - target * width()) > 1)
            return;
        target = null;
        show(Math.min(count() - 1, Math.max(0, Math.round(track.scrollLeft / width()))));
    }, { passive: true });

    // Swiping takes over from a step that is still scrolling.
    for (const swipe of ["touchstart", "wheel"])
        track.addEventListener(swipe, () => target = null, { passive: true });

    carousel.addEventListener("keydown", event => {
        const by = { ArrowLeft: -1, ArrowRight: 1 }[event.key];
        if (!by || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey)
            return;
        event.preventDefault();
        step(by);
    });

    // The same picture stays in view when e.g. the phone is turned.
    new ResizeObserver(() => scrollTo(shown, "instant")).observe(track);

    scrollTo(shown, "instant");
    if (focus)
        track.focus({ preventScroll: true });

    return { step };
}
