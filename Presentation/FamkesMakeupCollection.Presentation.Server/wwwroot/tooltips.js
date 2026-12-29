// A tooltip closes once the pointer leaves what it belongs to. When a finger that rests on a button starts to scroll the
// page, the browser cancels the touch. Safari on iPhones and iPads then sends "pointerleave" only to the element it finds
// under the finger, and not to the elements around it, which is where a tooltip listens. The tooltip would stay on the
// screen, on top of any form that is opened later. By then the finger can even be next to the button, so this remembers
// which tooltips it entered. A mouse doesn't have this problem.
const enteredTooltips = new Set();

document.addEventListener('pointerenter', event => {
    if (event.pointerType !== 'mouse' && event.target.matches?.('.mud-tooltip-root'))
        enteredTooltips.add(event.target);
}, true);

document.addEventListener('pointerleave', event => enteredTooltips.delete(event.target), true);

document.addEventListener('pointercancel', event => {
    for (const tooltip of enteredTooltips) {
        tooltip.dispatchEvent(new PointerEvent('pointerleave', {
            pointerId: event.pointerId,
            pointerType: event.pointerType,
            isPrimary: event.isPrimary
        }));
    }
    enteredTooltips.clear();
});
