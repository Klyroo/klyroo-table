// Run with: node --test tests/js/*.test.mjs
// The watch of a virtualized table's window (watchVirtualWindow): after a scroll that settles with one of Blazor 11's <Virtualize> spacers in
// view, it sends the empty wheel event that makes Virtualize take its next scroll as the user's and look at its spacers again.
// The DOM is a minimal stand-in: the scroll box, its tbody and the two spacers with their boxes.
import test from 'node:test';
import assert from 'node:assert/strict';

const { watchVirtualWindow } = await import('../../src/Klyroo.Table/wwwroot/Klyroo.Table.lib.module.js');

const rect = (top, height) => ({ top, bottom: top + height, height, left: 0, right: 100, width: 100 });

class Spacer {
    constructor(top, height) { this.top = top; this.height = height; }
    hasAttribute(name) { return name === 'data-blazor-virtualize-reserved-height'; }
    getBoundingClientRect() { return rect(this.top, this.height); }
}

/** A box 400px high at the top of the page, with a spacer before the rendered rows and one after. */
function setup() {
    const before = new Spacer(-1000, 1000);
    const after = new Spacer(800, 2000);
    const listeners = {};
    const wheels = [];
    const root = {
        isConnected: true,
        querySelector: selector => (selector === 'tbody' ? { firstElementChild: before, lastElementChild: after } : null),
        getBoundingClientRect: () => rect(0, 400),
        addEventListener: (type, listener) => { (listeners[type] ??= []).push(listener); },
        dispatchEvent: event => { wheels.push(event.type); return true; },
    };
    const scroll = () => listeners.scroll?.forEach(l => l());
    return { root, before, after, wheels, scroll, listeners };
}

test('a scroll that settles with the rendered rows in view sends nothing', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { root, wheels, scroll } = setup();
    watchVirtualWindow(root);
    scroll();
    t.mock.timers.tick(5000);
    assert.deepEqual(wheels, []);
});

test('a scroll that settles on a spacer nudges Virtualize until the rows are in view', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { root, before, wheels, scroll } = setup();
    watchVirtualWindow(root);
    // A script scrolled to the top: the spacer before the rows fills the box.
    before.top = 0;
    scroll();
    scroll();
    t.mock.timers.tick(99);
    assert.deepEqual(wheels, [], 'waits for the scroll to settle');
    t.mock.timers.tick(1);
    assert.deepEqual(wheels, ['wheel']);
    t.mock.timers.tick(250);
    assert.deepEqual(wheels, ['wheel', 'wheel'], 'tries again while the spacer is still in view');
    // Virtualize rendered the first rows: the spacer is gone.
    before.height = 0;
    for (let i = 0; i < 20; i++) t.mock.timers.tick(250);
    assert.equal(wheels.length, 2);
});

test('the nudges are bounded, and a new scroll starts them again', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { root, after, wheels, scroll } = setup();
    watchVirtualWindow(root);
    after.top = 100;
    scroll();
    for (let i = 0; i < 100; i++) t.mock.timers.tick(250);
    assert.equal(wheels.length, 8);
    scroll();
    t.mock.timers.tick(100);
    assert.equal(wheels.length, 9);
});

test('a box is watched once, and a box that left the page is left alone', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { root, before, wheels, scroll, listeners } = setup();
    watchVirtualWindow(root);
    watchVirtualWindow(root);
    assert.equal(listeners.scroll.length, 1);
    before.top = 0;
    root.isConnected = false;
    scroll();
    t.mock.timers.tick(5000);
    assert.deepEqual(wheels, []);
});

test('a spacer of a pixel or less is not a gap', t => {
    t.mock.timers.enable({ apis: ['setTimeout'] });
    const { root, before, wheels, scroll } = setup();
    watchVirtualWindow(root);
    before.top = 0;
    before.height = 1;
    scroll();
    t.mock.timers.tick(5000);
    assert.deepEqual(wheels, []);
});

