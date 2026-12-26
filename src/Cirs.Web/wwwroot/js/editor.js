// The map screen. It only draws and sends what the user did; the server decides everything else.
(function () {
    const root = document.getElementById('editor');
    const map = document.getElementById('map');
    const panel = document.getElementById('panel');
    const token = root.querySelector('[name=__RequestVerificationToken]').value;
    const W = 160, H = 56;
    let data, selected = null, run = null, wave = 0, drag = null;

    const $ = id => document.getElementById(id);
    const say = text => $('message').textContent = text || '';

    async function call(action, params, body) {
        const query = new URLSearchParams({ workspaceId: root.dataset.workspace, ...params });
        const options = action === 'Data' || action === 'Details' ? {} : {
            method: 'POST',
            headers: { RequestVerificationToken: token, 'Content-Type': 'application/json' },
            body: body ? JSON.stringify(body) : null
        };
        const response = await fetch(`/Editor/${action}?${query}`, options);
        if (!response.ok) { say('The server could not do that. Check the log.'); throw new Error(action); }
        const result = await response.json();
        say(result.errors ? result.errors.join(' ') : '');
        return result;
    }

    async function load() {
        data = await call('Data');
        const palette = $('palette');
        palette.querySelectorAll('button').forEach(b => b.remove());
        if (data.canEdit) data.types.forEach(type => {
            const item = el('button', { type: 'button', draggable: true }, type.name);
            item.ondragstart = e => e.dataTransfer.setData('text', type.id);
            item.onclick = () => add(type.id, 40 + data.facilities.length % 6 * 30, 40 + data.facilities.length % 9 * 70);
            palette.append(item);
        });
        draw();
    }

    function el(tag, attributes, text) {
        const node = document.createElement(tag);
        Object.assign(node, attributes);
        if (text) node.textContent = text;
        return node;
    }

    function shape(parent, tag, attributes, text) {
        const node = document.createElementNS('http://www.w3.org/2000/svg', tag);
        for (const key in attributes) node.setAttribute(key, attributes[key]);
        if (text) node.textContent = text;
        parent.append(node);
        return node;
    }

    const find = id => data.facilities.find(f => f.id === id);
    const point = e => { const box = map.getBoundingClientRect(); return { x: e.clientX - box.left, y: e.clientY - box.top }; };

    function draw() {
        map.textContent = '';
        const defs = shape(map, 'defs', {});
        const marker = shape(defs, 'marker', { id: 'arrow', viewBox: '0 0 10 10', refX: 9, refY: 5, markerWidth: 7, markerHeight: 7, orient: 'auto' });
        shape(marker, 'path', { d: 'M0 0L10 5L0 10z' });

        data.links.forEach(link => {
            const a = find(link.supplierId), b = find(link.consumerId);
            const service = data.services.find(s => s.id === link.serviceId).name;
            const line = shape(map, 'line', { x1: a.x + W, y1: a.y + H / 2, x2: b.x, y2: b.y + H / 2, class: 'link ' + service.toLowerCase(), 'marker-end': 'url(#arrow)' });
            shape(line, 'title', {}, `${service}: ${link.amount}. Click to remove.`);
            line.onclick = async () => {
                if (run || !data.canEdit || !confirm(`Remove this ${service} connection?`)) return;
                await call('Disconnect', { id: link.id });
                load();
            };
        });

        data.facilities.forEach(f => {
            const state = run ? run.frames[wave].states[run.ids.indexOf(f.id)] : '';
            const group = shape(map, 'g', { class: 'node' + (f.id === selected ? ' selected' : ''), 'data-state': state });
            shape(group, 'rect', { x: f.x, y: f.y, width: W, height: H, rx: 10 });
            shape(group, 'text', { x: f.x + 10, y: f.y + 23, class: 'node-name' }, f.name);
            shape(group, 'text', { x: f.x + 10, y: f.y + 43 }, state || data.types.find(t => t.id === f.typeId).name);
            group.onpointerdown = e => {
                const p = point(e);
                drag = { f, dx: p.x - f.x, dy: p.y - f.y, moved: false };
            };
            if (data.canEdit && !run) {
                const handle = shape(group, 'circle', { cx: f.x + W, cy: f.y + H / 2, r: 8, class: 'handle' });
                handle.onpointerdown = e => { e.stopPropagation(); drag = { from: f }; };
            }
        });
    }

    map.onpointermove = e => {
        if (!drag) return;
        const p = point(e);
        if (drag.from) {
            draw();
            shape(map, 'line', { x1: drag.from.x + W, y1: drag.from.y + H / 2, x2: p.x, y2: p.y, class: 'link' });
        } else if (data.canEdit && (drag.moved || Math.hypot(p.x - drag.dx - drag.f.x, p.y - drag.dy - drag.f.y) > 4)) {
            drag.moved = true;
            drag.f.x = Math.max(0, Math.round(p.x - drag.dx));
            drag.f.y = Math.max(0, Math.round(p.y - drag.dy));
            draw();
        }
    };

    window.onpointerup = async e => {
        const done = drag;
        drag = null;
        if (!done) return;
        if (done.from) {
            const p = point(e);
            const to = data.facilities.find(f => f !== done.from && p.x >= f.x && p.x <= f.x + W && p.y >= f.y && p.y <= f.y + H);
            if (!to) return draw();
            const result = await call('Connect', { from: done.from.id, to: to.id });
            await load();
            if (result.errors) say(result.errors.join(' '));
        } else if (done.moved) {
            call('Move', { id: done.f.id, x: done.f.x, y: done.f.y });
        } else {
            selected = done.f.id;
            $('run').disabled = false;
            draw();
            showDetails();
        }
    };

    map.ondragover = e => e.preventDefault();
    map.ondrop = e => {
        e.preventDefault();
        const p = point(e);
        add(e.dataTransfer.getData('text'), Math.round(p.x), Math.round(p.y));
    };

    async function add(typeId, x, y) {
        if (run) return;
        await call('Add', { typeId, x, y });
        load();
    }

    // The right-hand panel: fields for the selected facility, or the reasons during a test.
    async function showDetails() {
        panel.textContent = '';
        if (run) {
            const frame = run.frames[wave];
            panel.append(el('h3', {}, 'What changed'));
            (frame.changes.length ? frame.changes : ['No changes']).forEach(c => panel.append(el('p', {}, c)));
            panel.append(el('p', {}, 'Waiting to be checked: ' + frame.waiting));
            return;
        }
        if (selected === null) return panel.append(el('p', {}, 'Click a facility to see it. Drag its round dot onto another facility to supply it.'));

        const form = await call('Details', { id: selected });
        panel.textContent = '';
        function field(parent, label, object, key, type) {
            const wrap = el('label', {}, label);
            const input = el('input', { type, disabled: !data.canEdit });
            if (type === 'checkbox') input.checked = object[key]; else input.value = object[key];
            input.onchange = () => object[key] = type === 'checkbox' ? input.checked : type === 'number' ? Number(input.value) : input.value;
            wrap.append(input);
            parent.append(wrap);
        }
        field(panel, 'Name', form, 'name', 'text');
        field(panel, 'Town', form, 'town', 'text');
        field(panel, 'Importance (0 to 100)', form, 'criticality', 'number');
        field(panel, 'Online', form, 'isOnline', 'checkbox');
        form.services.forEach(row => {
            // Services this facility does not use stay folded away.
            const box = el('details', { open: row.supply > 0 || row.demand > 0 });
            box.append(el('summary', {}, row.label));
            field(box, 'Supplies', row, 'supply', 'number');
            field(box, 'Needs', row, 'demand', 'number');
            field(box, 'Backup', row, 'backup', 'number');
            panel.append(box);
        });
        if (!data.canEdit) return;

        const save = el('button', { type: 'button' }, 'Save');
        save.onclick = async () => {
            const result = await call('Save', {}, form);
            if (result.errors) return;
            await load();
            showDetails();
            say('Saved.');
        };
        const remove = el('button', { type: 'button' }, 'Delete');
        remove.onclick = async () => {
            if (!confirm(`Delete ${form.name}?`)) return;
            await call('Delete', { id: selected });
            selected = null;
            $('run').disabled = true;
            await load();
            showDetails();
        };
        panel.append(save, remove);
    }

    function showWave() {
        $('wave').textContent = run ? run.frames[wave].title : '';
        ['previous', 'next', 'reset'].forEach(id => $(id).hidden = !run);
        $('previous').disabled = wave === 0;
        $('next').disabled = !run || wave === run.frames.length - 1;
        draw();
        showDetails();
    }

    $('run').onclick = async () => { run = await call('Run', { id: selected }); wave = 0; showWave(); };
    $('previous').onclick = () => { wave--; showWave(); };
    $('next').onclick = () => { wave++; showWave(); };
    $('reset').onclick = () => { run = null; showWave(); };

    load().then(showDetails);
})();
