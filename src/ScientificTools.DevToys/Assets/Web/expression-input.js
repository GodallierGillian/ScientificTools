// Help for typing expressions, shared by the keypad and the plotter (ScientificTools DevToys extension).
// Closing parentheses are added with the opening ones, for the keys of the keypad as well as for the keyboard.
var expressionInput = (function () {
  'use strict';

  /** Counts the parentheses left open by a text (negative when there are too many closing ones). */
  const openCount = (text) => text.split('(').length - text.split(')').length;

  /** Gets whether a closing parenthesis can be added before a text: not in front of an operand, which belongs inside. */
  const canClose = (after) => !/^[\p{L}\p{N}_.(]/u.test(after);

  /** Gets whether a text ends with a name (variable, constant), and not with a number such as 0xF or 1e. */
  function endsWithName(text) {
    if (/(^|[^\p{L}\p{N}_.])0[xXbBoO][0-9a-fA-F]*$/u.test(text) || /(^|[^\p{L}_])[0-9.]+[eE]$/u.test(text)) return false;
    return /[\p{L}_][\p{L}\p{N}_]*$/u.test(text);
  }

  /** Moves the caret after the closing parentheses which end the text: "=" is never typed inside them. */
  function leaveParentheses(state) {
    const isInside = state.start === state.end && /^\)+\s*$/.test(state.text.slice(state.end));
    return isInside ? { text: state.text, start: state.text.length, end: state.text.length } : state;
  }

  /** Types "(": the selection is wrapped, or ")" is added after the caret. */
  function open(state) {
    const selected = state.text.slice(state.start, state.end);
    const after = state.text.slice(state.end);
    const closing = selected || canClose(after) ? ')' : '';
    const caret = state.start + 1 + selected.length + (selected ? 1 : 0);
    return { text: `${state.text.slice(0, state.start)}(${selected}${closing}${after}`, start: caret, end: caret };
  }

  /** Types ")": the one added automatically is passed over instead of being doubled. */
  function close(state) {
    const isPassed = state.start === state.end && state.text[state.end] === ')' && openCount(state.text) <= 0;
    const text = isPassed ? state.text : `${state.text.slice(0, state.start)})${state.text.slice(state.end)}`;
    return { text, start: state.start + 1, end: state.start + 1 };
  }

  /** Gets whether the caret is between a pair of parentheses, removed together. */
  const isInEmptyPair = (state) => state.start === state.end && state.text[state.start - 1] === '('
    && state.text[state.start] === ')' && openCount(state.text) <= 0;

  /**
   * Inserts the text of a key in place of the selection. "A" followed by "B", "2" or "(" is a product instead of another
   * name or a function call. When there is a previous result, an operator typed first continues it.
   */
  function insert(state, text, isBinary, hasAnswer = true) {
    if (text === ')') return close(state);
    if (text.trim() === '=') state = leaveParentheses(state);

    let before = state.text.slice(0, state.start);
    const after = state.text.slice(state.end);
    if (isBinary && before.trim() === '') before = hasAnswer ? 'ans' : before;
    else if (/^[\p{L}\p{N}_(.]/u.test(text) && endsWithName(before)) before += '*';
    else if (/^[0-9.]/.test(text) && /[)!]$/.test(before)) before += '*';

    if (text.endsWith('(')) {
      // Opens the parenthesis in the text completed with the name of the function.
      const start = before.length + text.length - 1;
      const selected = state.text.slice(state.start, state.end);
      return open({ text: before + text.slice(0, -1) + selected + after, start, end: start + selected.length });
    }

    const closing = canClose(after) ? ')'.repeat(Math.max(0, openCount(text))) : '';
    const caret = before.length + text.length;
    return { text: before + text + closing + after, start: caret, end: caret };
  }

  /** Removes the selection, or the last key before the caret: "sin(" and " + " are removed at once. */
  function removeLast(state) {
    let before = state.text.slice(0, state.start);
    let after = state.text.slice(state.end);
    if (state.start === state.end) {
      const shorter = before.replace(/(?:[a-z][a-z0-9]*\(| (?:[-+*/%&|=]|<<|>>|xor) |, |\^\(1\/|\^-1|(?<!\p{L})(?:ans|pi|phi|tau)|.)$/u, '');
      const removed = before.slice(shorter.length);
      if (openCount(removed) > 0 && after.startsWith(')') && openCount(state.text) <= 0) after = after.slice(1);
      before = shorter;
    }
    return { text: before + after, start: before.length, end: before.length };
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

  /** Reads the text and the caret of an input. */
  const read = (input) => ({ text: input.value, start: input.selectionStart, end: input.selectionEnd });

  /** Handles a key of the keyboard. The browser edits the text itself, which keeps its undo history. */
  function onKeyDown(event) {
    const input = event.target;
    if (event.isComposing || event.metaKey || (event.ctrlKey && !event.altKey)) return;
    const state = read(input);
    const page = input.ownerDocument;
    if (event.key === '(') {
      const next = open(state);
      const typed = next.text.slice(state.start, next.text.length - (state.text.length - state.end));
      if (!page.execCommand('insertText', false, typed)) return;
      input.setSelectionRange(next.start, next.end);
    } else if (event.key === ')' && close(state).text === state.text) {
      input.setSelectionRange(state.start + 1, state.start + 1);
    } else if (event.key === 'Backspace' && !event.altKey && isInEmptyPair(state)) {
      input.setSelectionRange(state.start - 1, state.start + 1);
      page.execCommand('delete');
    } else {
      if (event.key === '=') {
        const next = leaveParentheses(state);
        input.setSelectionRange(next.start, next.end);
      }
      return; // Typed by the browser.
    }
    event.preventDefault();
  }

  /**
   * Listens to an event of the inputs of a tool, which live in the page of DevToys. The page of the web view is loaded
   * again at each rendering: the listener replaces the one of the previous page.
   */
  function listen(host, tool, type, selector, handler) {
    const property = `scientificTools_${tool}_${type}`;
    if (host[property]) host.removeEventListener(type, host[property]);
    host[property] = (event) => { if (event.target.matches && event.target.matches(selector)) handler(event); };
    host.addEventListener(type, host[property]);
  }

  /** Helps typing in the inputs of a tool. */
  const attach = (host, tool, selector) => listen(host, tool, 'keydown', selector, onKeyDown);

  return { insert, open, close, isInEmptyPair, leaveParentheses, removeLast, store, exponent, read, listen, attach };
})();
if (typeof module !== 'undefined') module.exports = expressionInput;
