window.wichtlyChatScroll = (() => {
    const positions = new WeakMap();
    return {
        bottom(element) {
            if (element) element.scrollTop = element.scrollHeight;
        },
        nearBottom(element) {
            return !element || element.scrollHeight - element.clientHeight - element.scrollTop < 80;
        },
        remember(element) {
            if (element) positions.set(element, { height: element.scrollHeight, top: element.scrollTop });
        },
        restore(element) {
            const previous = element && positions.get(element);
            if (!previous) return;
            element.scrollTop = previous.top + element.scrollHeight - previous.height;
            positions.delete(element);
        }
    };
})();
