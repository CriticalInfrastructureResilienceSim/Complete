// Shows the waves one at a time. The server has already worked everything out.
(function () {
    const frames = JSON.parse(document.getElementById('frames').dataset.frames);
    const nodes = document.querySelectorAll('.network .node');
    const previous = document.getElementById('previous');
    const next = document.getElementById('next');
    let current = 0;

    function show() {
        const frame = frames[current];
        document.getElementById('wave-title').textContent = frame.Title;
        document.getElementById('waiting').textContent = frame.Waiting;

        nodes.forEach(function (node, i) {
            node.dataset.state = frame.States[i];
            node.querySelector('.node-state').textContent = frame.States[i];
        });

        const list = document.getElementById('changes');
        list.textContent = '';
        (frame.Changes.length ? frame.Changes : ['No changes']).forEach(function (change) {
            const item = document.createElement('li');
            item.textContent = change;
            list.appendChild(item);
        });

        previous.disabled = current === 0;
        next.disabled = current === frames.length - 1;
    }

    previous.addEventListener('click', function () { current--; show(); });
    next.addEventListener('click', function () { current++; show(); });
    show();
})();
