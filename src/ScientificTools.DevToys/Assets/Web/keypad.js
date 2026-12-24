// Keypad of the scientific calculator (ScientificTools DevToys extension).
// The keys are described by the data attributes written by KeypadHtmlBuilder. They edit the expression input of
// DevToys, in the parent page, at its caret; the commands click the buttons of the tool. Everything the keypad
// does is therefore also available without it.
(function () {
  'use strict';

  // ---------------------------------------------------------------------------------------------
  // Editing, without any access to the page
  // ---------------------------------------------------------------------------------------------

  /** Gets whether a text ends with a name (variable, constant), and not with a number such as 0xF or 1e. */
  function endsWithName(text) {
    if (/(^|[^\p{L}\p{N}_.])0[xXbBoO][0-9a-fA-F]*$/u.test(text) || /(^|[^\p{L}_])[0-9.]+[eE]$/u.test(text)) return false;
    return /[\p{L}_][\p{L}\p{N}_]*$/u.test(text);
  }

  /**
   * Inserts the text of a key in place of the selection. As on a calculator, an operator typed first continues the
   * previous result, and "A" followed by "B", "2" or "(" is a product instead of another name or a function call.
   */
  function insert(state, text, isBinary) {
    let before = state.text.slice(0, state.start);
    const after = state.text.slice(state.end);
    if (isBinary && before.trim() === '') before = 'ans';
    else if (/^[\p{L}\p{N}_(.]/u.test(text) && endsWithName(before)) before += '*';
    else if (/^[0-9.]/.test(text) && /[)!]$/.test(before)) before += '*';
    return { text: before + text + after, start: before.length + text.length, end: before.length + text.length };
  }

  /** Removes the selection, or the last key before the caret: "sin(" and " + " are removed at once. */
  function removeLast(state) {
    let before = state.text.slice(0, state.start);
    if (state.start === state.end) {
      before = before.replace(/(?:[a-z][a-z0-9]*\(| (?:[-+*/%&|=]|<<|>>|xor) |, |\^\(1\/|\^-1|(?<!\p{L})(?:ans|pi|phi|tau)|.)$/u, '');
    }
    return { text: before + state.text.slice(state.end), start: before.length, end: before.length };
  }

  /** Assigns the expression (or the previous result) to a variable, whose name is selected to be replaced. */
  function store(state) {
    if (/^\s*[\p{L}_][\p{L}\p{N}_]*\s*=/u.test(state.text)) return state;
    return { text: 'a = ' + (state.text.trim() || 'ans'), start: 0, end: 1 };
  }

  /** Inserts a power of ten: 3 gives 3e, ready for the exponent. */
  function exponent(state) {
    return insert(state, /[0-9.]$/.test(state.text.slice(0, state.start)) ? 'e' : '1e', false);
  }

  if (typeof module !== 'undefined') {
    module.exports = { insert, removeLast, store, exponent };
    return;
  }

  // ---------------------------------------------------------------------------------------------
  // Page
  // ---------------------------------------------------------------------------------------------

  const keypad = document.getElementById('keypad');
  if (!keypad || keypad.dataset.started) return;
  keypad.dataset.started = 'true';

  const host = window.parent.document;
  const menu = document.getElementById('menu');

  /** Commands run by clicking a button of the tool. */
  const HOST_BUTTONS = {
    evaluate: 'sc-evaluate',
    clear: 'sc-clear',
    previous: 'sc-previous',
    next: 'sc-next',
    fraction: 'sc-fraction',
    degrees: 'sc-angle-degrees',
    radians: 'sc-angle-radians',
  };

  /** Finds the expression input, whose identifier DevToys completes with a random suffix. */
  const findInput = () => host.querySelector('[id^="sc-expression"] input[type="text"]');

  /** Applies an edit to the expression input and tells DevToys about it. */
  function edit(change) {
    const input = findInput();
    if (!input) return;
    const next = change({ text: input.value, start: input.selectionStart, end: input.selectionEnd });
    const HostEvent = host.defaultView.Event;
    if (next.text !== input.value) {
      input.value = next.text;
      input.dispatchEvent(new HostEvent('input', { bubbles: true }));
      input.dispatchEvent(new HostEvent('change', { bubbles: true }));
    }
    input.setSelectionRange(next.start, next.end);
  }

  /** Moves the caret. */
  const move = (offset) => edit((s) => {
    const position = s.start !== s.end ? (offset < 0 ? s.start : s.end) : Math.max(0, Math.min(s.text.length, s.start + offset));
    return { text: s.text, start: position, end: position };
  });

  /** Turns SHIFT or ALPHA on, or everything off. */
  function setModifier(name) {
    keypad.dataset.modifier = keypad.dataset.modifier === name ? '' : name;
    // The standard keypad has no room above its keys: the labels themselves change.
    if (!keypad.classList.contains('standard')) return;
    for (const key of keypad.querySelectorAll('[data-shift-label]')) {
      key.dataset.label = key.dataset.label || key.textContent;
      key.textContent = keypad.dataset.modifier === 'shift' ? key.dataset.shiftLabel : key.dataset.label;
    }
  }

  /** Shows the choices of a key over the keypad. */
  function openMenu(key, name) {
    menu.replaceChildren(key.parentElement.querySelector(`template.${name}`).content.cloneNode(true));
    // The keys of the keypad are covered: without this one, the menu could not be left.
    const exit = keypad.querySelector('.row [data-command="exit"]');
    if (exit) menu.append(exit.cloneNode(true));
    menu.hidden = false;
  }

  /** Runs a command. */
  function run(command, key, menuName) {
    switch (command) {
      case 'shift':
      case 'alpha': setModifier(command); break;
      case 'menu': openMenu(key, menuName); break;
      case 'exit': break;
      case 'left': move(-1); break;
      case 'right': move(1); break;
      case 'delete': edit(removeLast); break;
      case 'store': edit(store); break;
      case 'exponent': edit(exponent); break;
      default: {
        const element = host.getElementById(HOST_BUTTONS[command]);
        if (element) (element.matches('button') ? element : element.querySelector('button') || element).click();
      }
    }
  }

  // The expression keeps the focus, so that the keyboard can still be used between two clicks.
  keypad.addEventListener('mousedown', (event) => event.preventDefault());
  keypad.addEventListener('click', (event) => {
    const key = event.target.closest('button');
    if (!key) {
      if (event.target === menu) menu.hidden = true;
      return;
    }
    const data = key.dataset;
    const modifier = keypad.dataset.modifier || '';
    menu.hidden = true;
    if (modifier === 'alpha' && data.letter) {
      edit((s) => insert(s, data.letter, false));
    } else if (modifier === 'shift' && data.shiftInsert) {
      edit((s) => insert(s, data.shiftInsert, data.shiftBinary === 'true'));
    } else if (modifier === 'shift' && data.shiftCommand) {
      run(data.shiftCommand, key, 'shift-menu');
    } else if (data.insert) {
      edit((s) => insert(s, data.insert, data.binary === 'true'));
    } else {
      run(data.command, key, 'menu');
    }

    // SHIFT and ALPHA only apply to the next key.
    if (modifier && data.command !== 'shift' && data.command !== 'alpha') setModifier(modifier);

    // Not after a key pressed with the keyboard, which would lose its focus.
    const input = findInput();
    if (input && event.detail > 0) input.focus({ preventScroll: true });
  });

  // Enter evaluates, as on a calculator.
  const input = findInput();
  if (input) {
    input.onkeydown = (event) => {
      if (event.key !== 'Enter') return;
      event.preventDefault();
      const button = host.getElementById(HOST_BUTTONS.evaluate);
      if (button) button.click();
    };
  }

  /** Gives the web view the height of the keypad. */
  function fitHeight() {
    const frame = window.frameElement;
    if (!frame) return;
    const border = frame.offsetHeight - frame.clientHeight;
    const height = `${Math.ceil(document.body.getBoundingClientRect().height) + border}px`;
    frame.style.height = height;
    frame.style.minHeight = height;
  }
  fitHeight();
  if (window.keypadObserver) window.keypadObserver.disconnect();
  window.keypadObserver = new ResizeObserver(fitHeight);
  window.keypadObserver.observe(document.body);
})();
