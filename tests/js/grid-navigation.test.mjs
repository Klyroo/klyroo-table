// Run with: node --test tests/js/*.test.mjs
// The grid keyboard mode of the table (KeyboardNavigation="Grid"). The DOM is a minimal stand-in: a scrolling root, a table, rows and cells, with the few selectors the script uses.
import test from 'node:test';
import assert from 'node:assert/strict';

let frames = [];
globalThis.requestAnimationFrame = callback => frames.push(callback);
const runFrames = () => {
    const now = frames;
    frames = [];
    now.forEach(f => f());
};

// Matches the simple selectors the script asks for: "tag", "[attr]", "[attr=value]", "tag[attr]", "tag:not([attr=value])", lists of them separated by commas.
function hasAll(element, attributes) {
    for (const [, name, value] of attributes.matchAll(/\[([^=\]]+)(?:=([^\]]*))?\]/g)) {
        if (!element.hasAttribute(name)) return false;
        if (value !== undefined && element.getAttribute(name) !== value.replace(/"/g, '')) return false;
    }
    return true;
}

function matches(element, selector) {
    return selector.split(',').some(part => {
        const m = /^([a-z]*)((?:\[[^\]]+\])*)((?::not\(\[[^\]]+\]\))*)$/i.exec(part.trim());
        if (!m) return false;
        if (m[1] && m[1].toLowerCase() !== element.tagName.toLowerCase()) return false;
        if (!hasAll(element, m[2])) return false;
        for (const [, inner] of m[3].matchAll(/:not\((\[[^\]]+\])\)/g)) if (hasAll(element, inner)) return false;
        return true;
    });
}

globalThis.Element = class Element {
    constructor(tagName, attributes = {}) {
        this.tagName = tagName.toUpperCase();
        this.attributes = new Map(Object.entries(attributes));
        this.children = [];
        this.parentElement = null;
        this.listeners = {};
    }

    append(...children) {
        for (const child of children) {
            child.parentElement = this;
            this.children.push(child);
        }
        return this;
    }

    getAttribute(name) { return this.attributes.has(name) ? this.attributes.get(name) : null; }

    setAttribute(name, value) { this.attributes.set(name, String(value)); }

    removeAttribute(name) { this.attributes.delete(name); }

    hasAttribute(name) { return this.attributes.has(name); }

    closest(selector) {
        for (let e = this; e; e = e.parentElement) if (matches(e, selector)) return e;
        return null;
    }

    contains(other) {
        for (let e = other; e; e = e.parentElement) if (e === this) return true;
        return false;
    }

    *descendants() {
        for (const child of this.children) {
            yield child;
            yield* child.descendants();
        }
    }

    querySelector(selector) { return this.querySelectorAll(selector)[0] ?? null; }

    querySelectorAll(selector) { return [...this.descendants()].filter(e => matches(e, selector)); }

    addEventListener(type, listener) { (this.listeners[type] ??= []).push(listener); }

    getBoundingClientRect() { return { height: 40 }; }

    focus() { document.activeElement = this; }

    get rows() { return [...this.descendants()].filter(e => e.tagName === 'TR'); }

    get cells() { return this.children.filter(e => e.tagName === 'TD' || e.tagName === 'TH'); }

    get cellIndex() { return this.parentElement.cells.indexOf(this); }
};

globalThis.document = { activeElement: null, cookie: '', addEventListener() {}, querySelector() { return null; } };
globalThis.getComputedStyle = element => ({ direction: element.getAttribute('dir') === 'rtl' ? 'rtl' : 'ltr' });

const { gridMove, gridNavigation, rowActivation } = await import('../../src/Klyroo.Table/wwwroot/Klyroo.Table.lib.module.js');

const row = (cells, attributes = {}, tag = 'td') => new Element('tr', attributes).append(...Array.from({ length: cells }, (_, i) => new Element(tag, { 'data-col': String(i) })));

// A table of a header and `body` rows of three cells, inside a root 200 px high (five rows of 40 px: a page is four rows).
function grid({ body = 4, virtual = null, attributes = {} } = {}) {
    const root = new Element('div', { 'data-slot': 'table-root' });
    root.clientHeight = 200;
    root.scrollTop = 0;
    const table = new Element('table', { role: 'grid', 'data-kly-grid': 'true', ...attributes });
    const head = new Element('thead').append(row(3, virtual ? { 'aria-rowindex': '1' } : {}, 'th'));
    const tbody = new Element('tbody');
    const indexes = virtual?.rendered ?? Array.from({ length: body }, (_, i) => i + 2);
    for (const index of indexes) tbody.append(row(3, virtual ? { 'aria-rowindex': String(index), 'data-slot': 'row' } : { 'data-slot': 'row' }));
    if (virtual) table.setAttribute('aria-rowcount', String(virtual.count));
    table.append(head, tbody);
    root.append(table);
    gridNavigation(root);
    return { root, table, tbody };
}

const press = (root, target, key, extra = {}) => {
    const event = { key, target, preventDefault() { this.defaultPrevented = true; }, defaultPrevented: false, ...extra };
    for (const listener of root.listeners.keydown ?? []) listener(event);
    return event;
};

const cellAt = (table, r, c) => table.rows[r].cells[c];

test('the arrows move between cells and stop at the edges', () => {
    assert.deepEqual(gridMove('ArrowRight', { row: 2, col: 0 }, { rows: 5, cols: 3 }), { row: 2, col: 1 });
    assert.deepEqual(gridMove('ArrowRight', { row: 2, col: 2 }, { rows: 5, cols: 3 }), { row: 2, col: 2 });
    assert.deepEqual(gridMove('ArrowLeft', { row: 2, col: 0 }, { rows: 5, cols: 3 }), { row: 2, col: 0 });
    assert.deepEqual(gridMove('ArrowDown', { row: 5, col: 1 }, { rows: 5, cols: 3 }), { row: 5, col: 1 });
    assert.deepEqual(gridMove('ArrowUp', { row: 1, col: 1 }, { rows: 5, cols: 3 }), { row: 1, col: 1 });
    assert.equal(gridMove('a', { row: 2, col: 0 }, { rows: 5, cols: 3 }), null);
});

test('right to left text swaps the horizontal arrows', () => {
    assert.deepEqual(gridMove('ArrowLeft', { row: 2, col: 0 }, { rows: 5, cols: 3 }, { rtl: true }), { row: 2, col: 1 });
    assert.deepEqual(gridMove('ArrowRight', { row: 2, col: 1 }, { rows: 5, cols: 3 }, { rtl: true }), { row: 2, col: 0 });
});

test('Home and End go to the ends of the row, and with Ctrl to the first and last row', () => {
    assert.deepEqual(gridMove('Home', { row: 3, col: 2 }, { rows: 9, cols: 4 }), { row: 3, col: 0 });
    assert.deepEqual(gridMove('End', { row: 3, col: 0 }, { rows: 9, cols: 4 }), { row: 3, col: 3 });
    assert.deepEqual(gridMove('Home', { row: 3, col: 2 }, { rows: 9, cols: 4 }, { ctrlKey: true }), { row: 1, col: 0 });
    assert.deepEqual(gridMove('End', { row: 3, col: 0 }, { rows: 9, cols: 4 }, { ctrlKey: true }), { row: 9, col: 3 });
});

test('PageUp and PageDown move by a page of rows and stop at the first and last row', () => {
    assert.deepEqual(gridMove('PageDown', { row: 2, col: 1 }, { rows: 100, cols: 3, page: 10 }), { row: 12, col: 1 });
    assert.deepEqual(gridMove('PageDown', { row: 95, col: 1 }, { rows: 100, cols: 3, page: 10 }), { row: 100, col: 1 });
    assert.deepEqual(gridMove('PageUp', { row: 5, col: 1 }, { rows: 100, cols: 3, page: 10 }), { row: 1, col: 1 });
});

test('the first cell is the one Tab reaches, and a move takes the Tab stop with it', () => {
    const { root, table } = grid();
    assert.equal(cellAt(table, 0, 0).getAttribute('tabindex'), '0');

    const event = press(root, cellAt(table, 0, 0), 'ArrowDown');
    assert.equal(event.defaultPrevented, true);
    assert.equal(document.activeElement, cellAt(table, 1, 0));
    assert.equal(cellAt(table, 1, 0).getAttribute('tabindex'), '0');
    assert.equal(cellAt(table, 0, 0).getAttribute('tabindex'), '-1');
    assert.equal(table.querySelectorAll('[data-kly-grid-cell]').length, 1);

    press(root, cellAt(table, 1, 0), 'End');
    assert.equal(document.activeElement, cellAt(table, 1, 2));
    press(root, cellAt(table, 1, 2), 'End', { ctrlKey: true });
    assert.equal(document.activeElement, cellAt(table, 4, 2));
    press(root, cellAt(table, 4, 2), 'PageUp');
    assert.equal(document.activeElement, cellAt(table, 0, 2));
});

test('keys typed in a field, on a resize handle or with Alt are left alone, and the toggles of a tree keep their arrows', () => {
    const { root, table } = grid();
    const field = new Element('input', { type: 'text' });
    cellAt(table, 1, 1).append(field);
    assert.equal(press(root, field, 'ArrowDown').defaultPrevented, false);

    const handle = new Element('div', { 'data-slot': 'col-resize' });
    cellAt(table, 0, 1).append(handle);
    assert.equal(press(root, handle, 'ArrowRight').defaultPrevented, false);

    const toggle = new Element('button', { 'data-slot': 'tree-toggle' });
    cellAt(table, 1, 0).append(toggle);
    assert.equal(press(root, toggle, 'ArrowRight').defaultPrevented, false);
    assert.equal(press(root, toggle, 'ArrowDown').defaultPrevented, true);
    assert.equal(document.activeElement, cellAt(table, 2, 0));

    assert.equal(press(root, cellAt(table, 2, 0), 'ArrowDown', { altKey: true }).defaultPrevented, false);
    assert.equal(press(root, cellAt(table, 2, 0), 'c', { ctrlKey: true }).defaultPrevented, false);
});

test('a control inside a cell moves the focus like its cell', () => {
    const { root, table } = grid();
    const box = new Element('input', { type: 'checkbox' });
    cellAt(table, 2, 0).append(box);
    press(root, box, 'ArrowRight');
    assert.equal(document.activeElement, cellAt(table, 2, 1));
});

test('a virtualized row out of the window is scrolled to and focused once it is rendered', () => {
    // Rows 10 to 14 of 100 are rendered (each 40 px high).
    const { root, table, tbody } = grid({ virtual: { count: 100, rendered: [10, 11, 12, 13, 14] } });
    const last = table.rows.find(r => r.getAttribute('aria-rowindex') === '14');

    const event = press(root, last.cells[1], 'ArrowDown');
    assert.equal(event.defaultPrevented, true);
    assert.equal(root.scrollTop, 40);
    assert.notEqual(document.activeElement?.parentElement?.getAttribute('aria-rowindex'), '15');

    // Virtualize renders the next row.
    tbody.append(row(3, { 'aria-rowindex': '15', 'data-slot': 'row' }));
    runFrames();
    assert.equal(document.activeElement.parentElement.getAttribute('aria-rowindex'), '15');
    assert.equal(document.activeElement.cellIndex, 1);
});

test('Ctrl+End in a virtualized table goes to the last row of the count, not of the window', () => {
    const { root, table, tbody } = grid({ virtual: { count: 100, rendered: [2, 3, 4] } });
    press(root, table.rows[1].cells[0], 'End', { ctrlKey: true });
    assert.equal(root.scrollTop, 98 * 40);
    tbody.append(row(3, { 'aria-rowindex': '100', 'data-slot': 'row' }));
    runFrames();
    assert.equal(document.activeElement.parentElement.getAttribute('aria-rowindex'), '100');
    assert.equal(document.activeElement.cellIndex, 2);
});

test('Enter on a cell of a clickable row activates the row in the grid mode only', () => {
    const { table } = grid();
    const r = table.rows[1];
    r.setAttribute('data-clickable', 'true');
    const enter = { key: 'Enter', target: r.cells[1], preventDefault() {} };
    assert.equal(rowActivation(enter, 'key')?.row, r);

    table.removeAttribute('data-kly-grid');
    assert.equal(rowActivation(enter, 'key'), null);
});

test('a header with column groups is walked by the columns the eye sees', () => {
    // Name (rowspan 2) | Work (colspan 2)   then   Team | Salary   then body rows of three cells.
    const root = new Element('div', { 'data-slot': 'table-root' });
    root.clientHeight = 200;
    const table = new Element('table', { role: 'grid', 'data-kly-grid': 'true' });
    const span = (element, props) => Object.assign(element, props);
    const name = span(new Element('th'), { rowSpan: 2 }), work = span(new Element('th'), { colSpan: 2 });
    const team = new Element('th'), salary = new Element('th');
    const head = new Element('thead').append(new Element('tr').append(name, work), new Element('tr').append(team, salary));
    const tbody = new Element('tbody').append(row(3, { 'data-slot': 'row' }), row(3, { 'data-slot': 'row' }));
    table.append(head, tbody);
    root.append(table);
    gridNavigation(root);
    const body = r => tbody.children[r].cells;

    press(root, name, 'ArrowRight');
    assert.equal(document.activeElement, work);
    press(root, work, 'ArrowDown');
    assert.equal(document.activeElement, team);
    press(root, team, 'ArrowRight');
    assert.equal(document.activeElement, salary);
    press(root, salary, 'ArrowDown');
    assert.equal(document.activeElement, body(0)[2]);
    press(root, body(0)[2], 'ArrowUp');
    assert.equal(document.activeElement, salary);
    press(root, salary, 'ArrowUp');
    assert.equal(document.activeElement, work);
    press(root, work, 'ArrowLeft');
    assert.equal(document.activeElement, name);
    // A header that spans the two rows goes down to the first row of data, not to the row of the group.
    press(root, name, 'ArrowDown');
    assert.equal(document.activeElement, body(0)[0]);
    press(root, body(0)[0], 'ArrowUp');
    assert.equal(document.activeElement, name);
    press(root, team, 'ArrowLeft');
    assert.equal(document.activeElement, name);
});

// ---- cell editing (EditMode): the browser opens, commits and cancels; .NET (played here by `server`) draws and removes the editor.
Element.prototype.dispatchEvent = function (event) {
    Object.defineProperty(event, 'target', { value: this, configurable: true });
    for (let e = this; e; e = e.parentElement) {
        for (const listener of e.listeners[event.type] ?? []) listener(event);
        if (!event.bubbles) break;
    }
    return true;
};

// A table in edit mode: a header and two rows of three cells, the first two of each row editable.
function editing(mode = 'cell', { refuse = false } = {}) {
    const { root, table } = grid({ body: 2, attributes: { 'data-kly-edit': mode } });
    for (const r of [1, 2]) for (const c of [0, 1]) cellAt(table, r, c).setAttribute('data-kly-editable', 'true');
    const sent = [];
    const changes = [];
    table.addEventListener('kly-cell-edit', e => {
        const cell = e.target;
        sent.push([e.detail.action, table.rows.indexOf(cell.parentElement), cell.cellIndex]);
        if (e.detail.action === 'start') {
            const field = new Element('input', { type: 'text', 'data-kly-edit-field': '' });
            field.listeners.change = [() => changes.push(field)];
            cell.append(new Element('div', { 'data-kly-editor': '' }).append(field));
        } else {
            const editor = cell.querySelector('[data-kly-editor]');
            if (e.detail.action === 'commit' && refuse) editor.append(new Element('p', { 'data-slot': 'cell-edit-error' }));
            else cell.children = cell.children.filter(child => child !== editor);
        }
    });
    return { root, table, sent, changes };
}

const fieldOf = cell => cell.querySelector('[data-kly-edit-field]');

test('F2 or Enter on an editable cell opens its editor and moves the focus into it', () => {
    const { root, table, sent } = editing();
    const cell = cellAt(table, 1, 0);
    assert.equal(press(root, cell, 'F2').defaultPrevented, true);
    runFrames();
    assert.deepEqual(sent, [['start', 1, 0]]);
    assert.equal(document.activeElement, fieldOf(cell));

    // Enter on a cell that is not editable is left to the grid.
    assert.equal(press(root, cellAt(table, 1, 2), 'Enter').defaultPrevented, false);
});

test('Enter commits the value of the field and moves down, Escape cancels and keeps the cell', () => {
    const { root, table, sent, changes } = editing();
    press(root, cellAt(table, 1, 1), 'Enter');
    runFrames();
    press(root, fieldOf(cellAt(table, 1, 1)), 'Enter');
    runFrames();
    assert.deepEqual(sent.at(-1), ['commit', 1, 1]);
    assert.equal(changes.length, 1);
    assert.equal(document.activeElement, cellAt(table, 2, 1));

    press(root, cellAt(table, 2, 1), 'Enter');
    runFrames();
    press(root, fieldOf(cellAt(table, 2, 1)), 'Escape');
    runFrames();
    assert.deepEqual(sent.at(-1), ['cancel', 2, 1]);
    assert.equal(changes.length, 1);
    assert.equal(document.activeElement, cellAt(table, 2, 1));
});

test('Tab commits and opens the next editable cell, on the next row past the end; Shift+Tab goes back', () => {
    const { root, table, sent } = editing();
    press(root, cellAt(table, 1, 0), 'F2');
    runFrames();
    press(root, fieldOf(cellAt(table, 1, 0)), 'Tab');
    runFrames();
    assert.deepEqual(sent.slice(1), [['commit', 1, 0], ['start', 1, 1]]);
    runFrames();
    assert.equal(document.activeElement, fieldOf(cellAt(table, 1, 1)));

    press(root, fieldOf(cellAt(table, 1, 1)), 'Tab');
    runFrames();
    runFrames();
    assert.deepEqual(sent.at(-1), ['start', 2, 0]);

    press(root, fieldOf(cellAt(table, 2, 0)), 'Tab', { shiftKey: true });
    runFrames();
    runFrames();
    assert.deepEqual(sent.at(-1), ['start', 1, 1]);
});

test('a refused value keeps the editor and the focus in its field', () => {
    const { root, table, sent } = editing('cell', { refuse: true });
    press(root, cellAt(table, 1, 0), 'F2');
    runFrames();
    const field = fieldOf(cellAt(table, 1, 0));
    press(root, field, 'Enter');
    runFrames();
    assert.deepEqual(sent.at(-1), ['commit', 1, 0]);
    assert.ok(cellAt(table, 1, 0).querySelector('[data-kly-editor]'));
    assert.equal(document.activeElement, field);
});

test('in row mode Enter commits without moving and Tab is left to the browser', () => {
    const { root, table, sent } = editing('row');
    press(root, cellAt(table, 1, 0), 'F2');
    runFrames();
    assert.equal(press(root, fieldOf(cellAt(table, 1, 0)), 'Tab').defaultPrevented, false);
    press(root, fieldOf(cellAt(table, 1, 0)), 'Enter');
    runFrames();
    assert.deepEqual(sent.at(-1), ['commit', 1, 0]);
    assert.equal(document.activeElement, cellAt(table, 1, 0));
});

test('a double click opens an editable cell, and a click inside an editor does not open it again', () => {
    const { root, table, sent } = editing();
    const cell = cellAt(table, 2, 0);
    for (const listener of root.listeners.dblclick) listener({ target: cell });
    runFrames();
    assert.deepEqual(sent, [['start', 2, 0]]);
    for (const listener of root.listeners.dblclick) listener({ target: fieldOf(cell) });
    assert.equal(sent.length, 1);
});

// .NET answering after a few frames, as over the circuit of a Server page: the message of a refused value is still drawn when the next commit or the cancel is sent.
function lateEditing() {
    const { root, table } = grid({ body: 2, attributes: { 'data-kly-edit': 'cell' } });
    for (const r of [1, 2]) for (const c of [0, 1]) cellAt(table, r, c).setAttribute('data-kly-editable', 'true');
    const pending = [];
    let refuse = true;
    table.addEventListener('kly-cell-edit', e => {
        const cell = e.target;
        const action = e.detail.action;
        pending.push(() => {
            const editor = cell.querySelector('[data-kly-editor]');
            if (action === 'start') {
                cell.append(new Element('div', { 'data-kly-editor': '' }).append(new Element('input', { type: 'text', 'data-kly-edit-field': '' })));
            } else if (action === 'commit' && refuse) {
                // A new render of the editor: its message is a new element.
                editor.children = editor.children.filter(child => child.getAttribute('data-slot') !== 'cell-edit-error');
                editor.append(new Element('p', { 'data-slot': 'cell-edit-error' }));
            } else {
                cell.children = cell.children.filter(child => child !== editor);
            }
        });
    });
    const answer = () => { runFrames(); pending.splice(0).forEach(apply => apply()); runFrames(); };
    return { root, table, answer, accept: () => { refuse = false; } };
}

test('after a refused value, a commit the server accepts later still moves down, and a cancel gives the focus back to the cell', () => {
    const { root, table, answer, accept } = lateEditing();
    press(root, cellAt(table, 1, 0), 'F2');
    answer();
    press(root, fieldOf(cellAt(table, 1, 0)), 'Enter');
    answer();
    assert.ok(cellAt(table, 1, 0).querySelector('[data-slot=cell-edit-error]'));
    assert.equal(document.activeElement, fieldOf(cellAt(table, 1, 0)));

    // Fixed: the old message is on screen until the answer, which closes the editor; the focus goes down.
    accept();
    press(root, fieldOf(cellAt(table, 1, 0)), 'Enter');
    runFrames();
    runFrames();
    answer();
    assert.equal(cellAt(table, 1, 0).querySelector('[data-kly-editor]'), null);
    assert.equal(document.activeElement, cellAt(table, 2, 0));

    // Refused again, then Escape: the cancel closes the editor and the focus is back on its cell.
    const { root: root2, table: table2, answer: answer2 } = lateEditing();
    press(root2, cellAt(table2, 2, 1), 'Enter');
    answer2();
    press(root2, fieldOf(cellAt(table2, 2, 1)), 'Enter');
    answer2();
    press(root2, fieldOf(cellAt(table2, 2, 1)), 'Escape');
    runFrames();
    runFrames();
    answer2();
    assert.equal(cellAt(table2, 2, 1).querySelector('[data-kly-editor]'), null);
    assert.equal(document.activeElement, cellAt(table2, 2, 1));
});

test('in row mode, Save or Cancel gives the focus back to its cell once the row is closed, and leaves it on the button while the row stays open', () => {
    const { root, table, sent } = editing('row');
    press(root, cellAt(table, 1, 0), 'F2');
    runFrames();
    // The buttons are drawn in the last editable cell of the row.
    const cell = cellAt(table, 1, 1);
    const save = new Element('button', { type: 'button', 'data-slot': 'row-edit-save' });
    const label = new Element('span', { 'data-slot': 'label' });
    save.append(label);
    cell.append(new Element('div', { 'data-kly-editor': '' }), new Element('div', { 'data-slot': 'row-edit-actions' }).append(save));
    save.focus();
    const click = target => (root.listeners.click ?? []).forEach(listener => listener({ target }));

    // .NET has not answered yet, or refused the row: the editors stay and so does the focus.
    click(label);
    runFrames();
    assert.equal(document.activeElement, save);

    // The row is closed: the button is gone, the focus goes to its cell.
    for (const c of table.rows[1].cells) c.children = [];
    sent.push(['commit', 1, 1]);
    runFrames();
    assert.equal(document.activeElement, cell);
});
