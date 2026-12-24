// Keypad of the scientific and graphing calculators (ScientificTools DevToys extension).
// The keys are described by the data attributes written by KeypadHtmlBuilder. They edit an input of DevToys,
// in the parent page, at its caret (see expression-input.js); the commands click the buttons of the tool. Everything the keypad
// does is therefore also available without it.
(function () {
  'use strict';

  const { insert, removeLast, store, exponent, read, listen, attach } = expressionInput;
  const keypad = document.getElementById('keypad');
  if (!keypad || keypad.dataset.started) return;
  keypad.dataset.started = 'true';

  const host = window.parent.document;
  const menu = document.getElementById('menu');

  /** The graphing calculator has several inputs, and no previous result to continue. */
  const isGraph = keypad.dataset.target === 'graph';

  /** Commands run by clicking a button of the tool. */
  const HOST_BUTTONS = {
    evaluate: 'sc-evaluate',
    clear: 'sc-clear',
    previous: 'sc-previous',
    next: 'sc-next',
    fraction: 'sc-fraction',
    degrees: isGraph ? 'gc-angle-degrees' : 'sc-angle-degrees',
    radians: isGraph ? 'gc-angle-radians' : 'sc-angle-radians',
  };

  // DevToys completes the identifiers of the inputs with a random suffix.
  const INPUTS = isGraph ? '[id^="gc-function-"] input[type="text"]' : '[id^="sc-expression"] input[type="text"]';

  /** Finds the input to edit: for the graph, the last one used, otherwise the last curve. */
  function findInput() {
    const inputs = [...host.querySelectorAll(INPUTS)].filter((input) => input.offsetParent);
    return inputs.find((input) => input === host.scientificTools_lastCurve) || inputs[inputs.length - 1] || host.querySelector(INPUTS);
  }

  /** Applies an edit to the expression input and tells DevToys about it. */
  function edit(change) {
    const input = findInput();
    if (!input) return;
    const next = change(read(input));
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
      case 'empty': edit(() => ({ text: '', start: 0, end: 0 })); break;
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
      edit((s) => insert(s, data.letter, false, !isGraph));
    } else if (modifier === 'shift' && data.shiftInsert) {
      edit((s) => insert(s, data.shiftInsert, data.shiftBinary === 'true', !isGraph));
    } else if (modifier === 'shift' && data.shiftCommand) {
      run(data.shiftCommand, key, 'shift-menu');
    } else if (data.insert) {
      edit((s) => insert(s, data.insert, data.binary === 'true', !isGraph));
    } else {
      run(data.command, key, 'menu');
    }

    // SHIFT and ALPHA only apply to the next key.
    if (modifier && data.command !== 'shift' && data.command !== 'alpha') setModifier(modifier);

    // Not after a key pressed with the keyboard, which would lose its focus.
    const input = findInput();
    if (input && event.detail > 0) input.focus({ preventScroll: true });
  });

  // A curve is edited by the keypad once it has had the focus.
  if (isGraph) {
    listen(host, 'graph', 'focusin', INPUTS, (event) => { host.scientificTools_lastCurve = event.target; });
  } else {
    attach(host, 'calculator', INPUTS);
  }

  // Enter evaluates, as on a calculator.
  const input = isGraph ? null : findInput();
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
