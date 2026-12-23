/* Klyroo.Table.lib.module.js
   JavaScript initializer and browser helpers of Klyroo.Table (Klyroo.tools: focus handling, column resize, saved column preferences, virtual row focus, the row activation of the table).
   The original source of most of this file is not in any repository: it is minified output, now MAINTAINED BY HAND. Edit it here (the readable parts, such as the row activation near
   the end, are meant to stay readable), keep the exports at the end, and run `node --test tests/js/*.test.mjs` after a change. See CONTRIBUTING.md. */
function h(t,e=!0){if(!e||!t)return"";let n;try{n=new URL(t).pathname}catch{return""}try{n=decodeURIComponent(n)}catch{}let o=n.replace(/\/+$/,"");return o.startsWith("/")?o:""}function E(t,e=!0){let n=h(t,e);return/[;\u0000-\u001f\u007f]/.test(n)?"/":n?encodeURI(n):"/"}function Q(t){let e=new TextEncoder;return t.split("/").filter(Boolean).map(n=>[...n].map(o=>/[A-Za-z0-9_-]/.test(o)?o:[...e.encode(o)].map(r=>"~"+r.toString(16).padStart(2,"0")).join("")).join("")).join(".")}function w(t,e){return t?`${e}.${Q(t)}~~`:e}var tt="klyroo-timezone",et=/^[A-Za-z0-9_/+-]{1,64}$/,nt=400*24*60*60;function S(){try{return Intl.DateTimeFormat().resolvedOptions().timeZone||null}catch{return null}}function $(t,e,n="http:"){if(!e||!et.test(e))return!1;let o=!!t.querySelector?.("base[href]"),r=w(h(t.baseURI,o),tt);if(t.cookie.split("; ").find(a=>a.startsWith(r+"="))===`${r}=${e}`)return!1;let s=n==="https:"?"; Secure":"";return t.cookie=`${r}=${e}; path=${E(t.baseURI,o)}; max-age=${nt}; SameSite=Lax${s}`,!0}function _(t){let e=[];for(let n of t.querySelectorAll("[data-kly-prune]"))n.disabled||n.value!==""||(n.disabled=!0,e.push(n));return()=>{for(let n of e)n.disabled=!1}}var ot="klyroo-dl-cols",P=600,M=3e3,I=32,A=/^[A-Za-z0-9_-]{1,64}$/,W=/^v1!(?:[A-Za-z0-9._~*'-]+!)*[A-Za-z0-9._~*'-]+$/,rt=/^[A-Za-z0-9._~!*'-]{1,3000}$/,it=365*24*60*60;function B(t){let e=!!t.querySelector?.("base[href]");return{name:w(h(t.baseURI,e),ot),path:E(t.baseURI,e)}}function q(t){try{return t.documentElement?.getAttribute?.("data-kly-host")==="webview"}catch{return!1}}function z(t){try{return t??globalThis.localStorage??null}catch{return null}}function F(t,e,n){if(q(t))try{return z(n)?.getItem(e.name)??null}catch{return null}if(!t.cookie)return null;let o=e.name+"=",r=t.cookie.split("; ").find(i=>i.startsWith(o));return r?r.slice(o.length):null}function N(t){if(!t||!rt.test(t))return[];let e=[],n=new Set;for(let o of t.split("!!")){if(!o)continue;let r=o.indexOf(".");if(r<=0)continue;let i=o.slice(0,r),s=o.slice(r+1);if(!(!A.test(i)||n.has(i))&&!(!s||s.length>P||!W.test(s))&&(n.add(i),e.push([i,s]),e.length>=I))break}return e}function T(t){return t.map(([e,n])=>`${e}.${n}`).join("!!")}function D(t,e,n){if(!e||!A.test(e))return null;let o=B(t),r=F(t,o,n),i=N(r).find(([s])=>s===e);return i?i[1]:null}function K(t,e,n,o="http:",r){if(!e||!A.test(e)||n&&(n.length>P||!W.test(n)))return!1;let i=B(t),s=N(F(t,i,r)).filter(([c])=>c!==e);if(n){for(s.unshift([e,n]);s.length>I;)s.pop();for(;s.length>1&&T(s).length>M;)s.pop()}let a=T(s);if(a.length>M)return!1;if(q(t))try{let c=z(r);return c?(a?c.setItem(i.name,a):c.removeItem(i.name),!0):!1}catch{return!1}let u=o==="https:"?"; Secure":"";return a?(t.cookie=`${i.name}=${a}; path=${i.path}; max-age=${it}; SameSite=Lax${u}`,!0):(t.cookie=`${i.name}=; path=${i.path}; max-age=0; SameSite=Lax${u}`,!0)}function st(t,e,n,o,r={}){let i=r.shift?64:16,s=r.rtl?"ArrowLeft":"ArrowRight",a=r.rtl?"ArrowRight":"ArrowLeft",u=c=>Math.min(o,Math.max(n,Math.round(c)));switch(t){case s:return u(e+i);case a:return u(e-i);case"Home":return u(n);case"End":return u(o);case"Delete":case"Backspace":return"reset";default:return null}}function ct(t,e,n,o,r=!1){return Math.min(o,Math.max(n,Math.round(t+(r?-e:e))))}var C=["width","minWidth","maxWidth","boxSizing","overflow","textOverflow"];function R(t){let e=t.closest("table");if(!e)return[];let n=t.cellIndex,o=t.parentElement.cells.length,r=[];for(let i of e.rows)i.cells.length===o&&i.cells[n]&&r.push(i.cells[n]);return r}function L(t,e,n){let o=k(t,e),r=`${n}px`;o&&(o.style.width=r);for(let i of R(e))i.style.width=r,i.style.minWidth=r,i.style.maxWidth=r,i.style.boxSizing="border-box",i.style.overflow="hidden",i.style.textOverflow="ellipsis";y(t,n)}function k(t,e){return e.closest("table")?.querySelector(`col[data-col-key="${CSS.escape(t.getAttribute("data-col-key"))}"]`)}function at(t,e){let n=k(t,e),o=n?.style.width??"",r=R(e).map(i=>[i,C.map(s=>i.style[s])]);return()=>{n&&(n.style.width=o);for(let[i,s]of r)C.forEach((a,u)=>i.style[a]=s[u])}}function Y(t,e){let n=Number(t.getAttribute("data-default-width"));if(n>0)return L(t,e,n);let o=k(t,e);o&&(o.style.width="");for(let r of R(e))for(let i of C)r.style[i]="";y(t,Math.round(e.getBoundingClientRect().width))}function y(t,e){t.setAttribute("aria-valuenow",String(e));let n=t.getAttribute("data-value-text");n&&t.setAttribute("aria-valuetext",n.replace("{0}",String(e)))}function v(t,e){t.dispatchEvent(new CustomEvent("kly-change",{bubbles:!0,detail:{value:String(e),sequence:0}}))}function Z(t){return[Number(t.getAttribute("data-min-width"))||64,Number(t.getAttribute("data-max-width"))||900]}function U(t){if(!t)return;let e=new WeakMap;t.addEventListener("focusin",n=>{let o=n.target instanceof Element?n.target.closest('[data-slot="col-resize"]'):null,r=o?.closest("th");o&&r&&y(o,Math.round(r.getBoundingClientRect().width))}),t.addEventListener("keydown",n=>{let o=n.target instanceof Element?n.target.closest('[data-slot="col-resize"]'):null,r=o?.closest("th");if(!o||!r||n.altKey||n.ctrlKey||n.metaKey)return;let[i,s]=Z(o),a=getComputedStyle(r).direction==="rtl",u=Math.round(r.getBoundingClientRect().width),c=st(n.key,u,i,s,{rtl:a,shift:n.shiftKey});if(c!==null){if(n.preventDefault(),n.stopPropagation(),c==="reset"){Y(o,r),clearTimeout(e.get(o)),v(o,"reset");return}L(o,r,c),clearTimeout(e.get(o)),e.set(o,setTimeout(()=>v(o,c),200))}}),t.addEventListener("dblclick",n=>{let o=n.target instanceof Element?n.target.closest('[data-slot="col-resize"]'):null,r=o?.closest("th");!o||!r||(Y(o,r),v(o,"reset"))}),t.addEventListener("pointerdown",n=>{if(n.button!==0)return;let o=n.target instanceof Element?n.target.closest('[data-slot="col-resize"]'):null;if(!o)return;let r=o.closest("th");if(!r)return;n.preventDefault();let[i,s]=Z(o),a=getComputedStyle(r).direction==="rtl",u=n.clientX,c=Math.round(r.getBoundingClientRect().width),f=c,b=at(o,r);o.focus({preventScroll:!0}),o.setPointerCapture?.(n.pointerId),o.setAttribute("data-resizing","true");let m=x=>{f=ct(c,x.clientX-u,i,s,a),L(o,r,f)},p=x=>{o.removeEventListener("pointermove",m),o.removeEventListener("pointerup",l),o.removeEventListener("pointercancel",d),o.removeAttribute("data-resizing"),x&&f!==c&&v(o,f)},l=()=>p(!0),d=()=>{b(),y(o,c),p(!1)};o.addEventListener("pointermove",m),o.addEventListener("pointerup",l),o.addEventListener("pointercancel",d)})}function ut(t,e,n){for(let o=0;o<t.length;o++){if(o===e)continue;let{top:r,bottom:i}=t[o];if(n>=r&&n<=i){let s=n<(r+i)/2?"before":"after";return s==="after"&&o===e-1||s==="before"&&o===e+1?null:{index:o,side:s}}}return null}function j(t){t&&t.addEventListener("pointerdown",e=>{if(e.button!==0)return;let n=e.target instanceof Element?e.target.closest("[data-col-grip]"):null,o=n?.closest('[data-slot="columns-item"]'),r=o?.parentElement;if(!n||!o||!r)return;e.preventDefault();let i=[...r.children].filter(l=>l.matches('[data-slot="columns-item"]')),s=i.indexOf(o),a=e.clientY,u=null;n.setPointerCapture?.(e.pointerId),o.setAttribute("data-dragging","true");let c=l=>{for(let d of i)d.removeAttribute("data-drop");l&&i[l.index].setAttribute("data-drop",l.side)},f=l=>{o.style.transform=`translateY(${l.clientY-a}px)`,u=ut(i.map(d=>d.getBoundingClientRect()),s,l.clientY),c(u)},b=l=>{if(n.removeEventListener("pointermove",f),n.removeEventListener("pointerup",m),n.removeEventListener("pointercancel",p),o.removeAttribute("data-dragging"),o.style.transform="",c(null),l&&u){let d=i[u.index].getAttribute("data-col-key");n.dispatchEvent(new CustomEvent("kly-change",{bubbles:!0,detail:{value:`${u.side}:${d}`,sequence:0}}))}},m=()=>b(!0),p=()=>b(!1);n.addEventListener("pointermove",f),n.addEventListener("pointerup",m),n.addEventListener("pointercancel",p)})}var X=new WeakSet;function lt(t,e){let n=[];for(let o=e;o&&o!==t;o=o.parentElement){if(!o.parentElement)return null;n.unshift([...o.parentElement.children].indexOf(o))}return n}function dt(t,e){let n=t;for(let o of e)if(n=n?.children[o],!n)return null;return n}var O=()=>{let t=document.activeElement;return!t||t===document.body||!t.isConnected};function G(t){if(!t||X.has(t)||typeof MutationObserver>"u")return;X.add(t);let e=null,n=null;t.addEventListener("focusin",r=>{let i=r.target instanceof Element?r.target.closest("tr[data-slot=row][aria-rowindex]"):null;e=i&&i.contains(r.target)?{element:r.target,row:i.getAttribute("aria-rowindex"),path:lt(i,r.target)}:null});let o=()=>{n=null};document.addEventListener("focusin",r=>{t.contains(r.target)||o()},!0),document.addEventListener("pointerdown",r=>{r.target!==t&&(o(),e=null)},!0),document.addEventListener("keydown",o,!0),new MutationObserver(r=>{for(let i of r){for(let s of i.removedNodes)e&&s instanceof Element&&s.contains(e.element)&&O()&&e.path&&(n={row:e.row,path:e.path},e=null);if(n)for(let s of i.addedNodes){if(!(s instanceof Element)||!s.matches("tr[data-slot=row]")||s.getAttribute("aria-rowindex")!==n.row)continue;let a=dt(s,n.path);a&&typeof a.focus=="function"&&O()&&(n=null,requestAnimationFrame(()=>{O()&&!a.disabled&&a.isConnected&&a.focus({preventScroll:!0})}))}}}).observe(t,{childList:!0,subtree:!0})}function J(){if(!(typeof document>"u"))try{$(document,S(),location.protocol)}catch{}}J();function ft(t){if(!t)return;let e=document.activeElement;e&&t.contains(e)&&!e.disabled&&e.getAttribute("aria-disabled")!=="true"||t.querySelector('[aria-current="page"]')?.focus()}function mt(t){let e=t?.closest("[data-slot=root]")?.querySelector("[data-slot=table-root]");e&&(e.scrollTop=0,e.focus())}function pt(t){document.getElementById(t)?.focus()}function ht(t){let e=t?.closest("[data-slot=root]"),n=()=>{let r=document.activeElement;return!r||r===document.body||!r.isConnected||r.getClientRects().length===0},o=()=>(e?.querySelector("input[data-select=all]:not(:disabled)")??e?.querySelector("[data-slot=table-root]"))?.focus();requestAnimationFrame(()=>setTimeout(()=>{if(n())return o();if(!e)return;let r=document.activeElement,i=()=>{s.disconnect(),document.removeEventListener("pointerdown",i,!0),document.removeEventListener("keydown",i,!0)},s=new MutationObserver(()=>{r.isConnected?document.activeElement!==r&&i():(i(),n()&&o())});s.observe(e,{childList:!0,subtree:!0}),document.addEventListener("pointerdown",i,!0),document.addEventListener("keydown",i,!0)},0))}var g=new WeakMap;function gt(t){let e=t?.closest("tr, [data-slot=grid-card], [data-slot=summary-row]"),n=t?.closest("[data-slot=table-root], [data-slot=grid-root]");if(!e||!n)return;g.get(e)?.();let o=c=>c.getClientRects().length>0&&!c.disabled,r=c=>[...c?.querySelectorAll("[data-slot=row-actions-trigger], [data-slot=row-actions-phone]")??[]].find(o)??[...c?.querySelectorAll("[data-row-action-anchor]")??[]].find(o),i=e.nextElementSibling,s=()=>{let c=document.activeElement;return!c||c===document.body||!c.isConnected||c.getClientRects().length===0},a=()=>{u.disconnect(),document.removeEventListener("pointerdown",a,!0),document.removeEventListener("keydown",a,!0),g.get(e)===a&&g.delete(e)},u=new MutationObserver(()=>{if(e.isConnected||(a(),!s()))return;((i?.isConnected?r(i):null)??n).focus()});u.observe(n,{childList:!0,subtree:!0}),document.addEventListener("pointerdown",a,!0),document.addEventListener("keydown",a,!0),g.set(e,a)}function bt(t){let e=t?.closest("tr, [data-slot=grid-card], [data-slot=summary-row]");e&&g.get(e)?.()}typeof document<"u"&&(document.addEventListener("submit",t=>{t.target instanceof HTMLFormElement&&t.target.method==="get"&&setTimeout(_(t.target),0)},!0),U(document),j(document));function Et(t){if(typeof document>"u")return null;try{return D(document,t)}catch{return null}}function wt(t,e){if(typeof document>"u")return!1;try{return K(document,t,e,location.protocol)}catch{return!1}}function vt(t,...e){if(t)for(let n of e){let o=t.querySelector(n);if(o&&!o.disabled){o.focus({preventScroll:!1});return}}}var V=new WeakSet;function yt(t){if(!t||V.has(t)||typeof ResizeObserver>"u")return;let e=t.querySelector("th[data-key=actions]");if(!e)return;V.add(t);let n=()=>t.style.setProperty("--kly-actions-w",`${Math.round(e.getBoundingClientRect().width)}px`);new ResizeObserver(n).observe(e),n()}function xt(){return typeof window<"u"&&typeof window.matchMedia=="function"&&window.matchMedia("(max-width: 767.98px)").matches}var St={version:1,timeZone:S,focusPage:ft,focusId:pt,focusTable:mt,focusSelectAll:ht,watchRowRemoval:gt,stopRowRemovalWatch:bt,keepVirtualFocus:keepVirtualTable,readColumnPrefs:Et,writeColumnPrefs:wt,focusIn:vt,watchActionsWidth:yt,isPhoneViewport:xt,gridNavigation:gridNavigation};globalThis.Klyroo=Object.assign(globalThis.Klyroo??{},{tools:St});var H=[];function At(){if(H.length!==0)for(let t of document.querySelectorAll(H.join(",")))typeof t.refresh=="function"&&t.refresh()}
/* Row activation of KlyDataListTable (OnRowClick). .NET cannot see which element a click landed on, so the browser decides: a click or a key that is a real activation of a row
   (not on a control inside it, not ending a text selection, Enter or Space on the row itself) is announced as a bubbling "kly-row-activate" event on the row, and the custom event
   "klyrowactivate" carries it to .NET. Nothing else reaches .NET, so a click on a checkbox or a key typed in a field costs no round trip. */
var ROW_INTERACTIVE='a[href],button,input,select,textarea,label,summary,[role=button],[role=link],[role=checkbox],[role=switch],[role=menuitem],[role=tab],[contenteditable=""],[contenteditable=true],[data-row-ignore]';
function rowActivation(event,kind){
  var target=event.target instanceof Element?event.target:null;
  var row=target?target.closest("tr[data-slot=row][data-clickable]"):null;
  if(!row)return null;
  var detail={shiftKey:!!event.shiftKey,ctrlKey:!!event.ctrlKey,altKey:!!event.altKey,metaKey:!!event.metaKey,key:null};
  if(kind==="key"){
    // In the grid keyboard mode the focus is on a cell: Enter or Space on a cell of the row is the same as on the row.
    var onCell=target!==row&&target.parentElement===row&&/^t[dh]$/i.test(target.tagName||"")&&!!row.closest("table[data-kly-grid]");
    if((target!==row&&!onCell)||(event.key!=="Enter"&&event.key!==" ")||event.altKey||event.ctrlKey||event.metaKey)return null;
    if(event.key===" ")event.preventDefault();
    detail.key=event.key;
    return{row:row,detail:detail};
  }
  var inner=target.closest(ROW_INTERACTIVE);
  if(inner&&inner!==row&&row.contains(inner))return null;
  var selection=typeof globalThis.getSelection==="function"?globalThis.getSelection():null;
  if(selection&&!selection.isCollapsed&&String(selection).length>0&&row.contains(selection.anchorNode))return null;
  return{row:row,detail:detail};
}
function announceRowActivation(event,kind){
  var activation=rowActivation(event,kind);
  if(activation)activation.row.dispatchEvent(new CustomEvent("kly-row-activate",{bubbles:true,detail:activation.detail}));
}
// One pair of listeners per page, even when the module is loaded twice (two copies of the package, a hot reload).
var ROW_LISTENERS=typeof Symbol==="function"?Symbol.for("klyroo.table.rowActivation"):"__klyrooTableRowActivation";
if(typeof document<"u"&&!document[ROW_LISTENERS]){
  document[ROW_LISTENERS]=true;
  document.addEventListener("click",e=>announceRowActivation(e,"click"));
  document.addEventListener("keydown",e=>announceRowActivation(e,"key"));
}
var rowEventsRegistered=false;
function registerRowEvents(blazor){
  if(rowEventsRegistered||typeof blazor?.registerCustomEventType!=="function")return;
  rowEventsRegistered=true;
  try{
    blazor.registerCustomEventType("klyrowactivate",{browserEventName:"kly-row-activate",createEventArgs:e=>({shiftKey:e.detail.shiftKey,ctrlKey:e.detail.ctrlKey,altKey:e.detail.altKey,metaKey:e.detail.metaKey,key:e.detail.key})});
  }catch{
    // Already registered by another copy of this module: that registration serves this page.
  }
  try{
    blazor.registerCustomEventType("klycelledit",{browserEventName:"kly-cell-edit",createEventArgs:e=>({action:e.detail.action})});
  }catch{
    // Same: another copy registered it.
  }
}
/* Grid keyboard navigation of KlyDataListTable (KeyboardNavigation="Grid"). The table has role=grid and one cell at a time is in the Tab order (a roving tabindex): the arrows move the
   focus to the next cell, Home and End to the first and last cell of the row (with Ctrl, of the first and last row), PageUp and PageDown by a screen of rows. Rows are numbered by their
   aria-rowindex when the table is virtualized (only the rows near the viewport exist), by their place otherwise; a row that is not rendered yet is scrolled to, and focused once
   Virtualize renders it. Keys are left alone in a field, a menu and a column resize handle, and ArrowLeft and ArrowRight on the toggle of a tree or a detail row, which expand and
   collapse. Controls inside a cell stay in the Tab order. */
var GRID_TYPING='input:not([type=checkbox]):not([type=radio]):not([type=button]),textarea,select,[contenteditable=""],[contenteditable=true],[role=menu],[role=listbox],[role=combobox],[data-slot=col-resize]';
var GRID_OWN_ARROWS='[data-slot=tree-toggle],[data-slot=detail-toggle]';
// Where a key moves the focus: position and result are {row, col}, row from 1 (the header) to bounds.rows, col from 0; null for a key that does not move.
function gridMove(key,position,bounds,options){
  options=options||{};
  var rows=Math.max(1,bounds.rows),last=Math.max(0,bounds.cols-1),page=Math.max(1,bounds.page||1);
  var row=Math.min(rows,Math.max(1,position.row)),col=Math.min(last,Math.max(0,position.col));
  var forward=options.rtl?"ArrowLeft":"ArrowRight",back=options.rtl?"ArrowRight":"ArrowLeft";
  switch(key){
    case forward:col=Math.min(last,col+1);break;
    case back:col=Math.max(0,col-1);break;
    case"ArrowDown":row=Math.min(rows,row+1);break;
    case"ArrowUp":row=Math.max(1,row-1);break;
    case"Home":if(options.ctrlKey)row=1;col=0;break;
    case"End":if(options.ctrlKey)row=rows;col=last;break;
    case"PageDown":row=Math.min(rows,row+page);break;
    case"PageUp":row=Math.max(1,row-page);break;
    default:return null;
  }
  return{row:row,col:col};
}
function gridRows(table){
  var out=[];
  for(var r of table.rows)if(r.cells.length>0&&r.getAttribute("data-slot")!=="skeleton-row")out.push(r);
  return out;
}
function gridRowNumber(row,rows){
  var n=Number(row.getAttribute("aria-rowindex"));
  return n>0?n:rows.indexOf(row)+1;
}
function gridFindRow(table,n){
  var rows=gridRows(table);
  for(var r of rows)if(gridRowNumber(r,rows)===n)return r;
  return null;
}
// The cells of a row by visual column: a cell that spans columns fills each of them, and in a header with column groups a cell of a row above that spans rows down fills its place too.
function gridSlots(row){
  var head=row.parentElement&&String(row.parentElement.tagName||"").toUpperCase()==="THEAD"?row.parentElement:null;
  var rows=head?Array.from(head.rows):[row],grid=rows.map(function(){return[];});
  for(var y=0;y<rows.length;y++){
    var x=0;
    for(var cell of rows[y].cells){
      while(grid[y][x])x++;
      var span=Math.max(1,Number(cell.colSpan)||1),down=head?Math.max(1,Number(cell.rowSpan)||1):1;
      for(var dy=y;dy<Math.min(rows.length,y+down);dy++)for(var dx=x;dx<x+span;dx++)grid[dy][dx]=cell;
      x+=span;
    }
  }
  return grid[rows.indexOf(row)]||[];
}
function gridCellOf(table,target){
  var cell=target.closest("td,th");
  if(cell&&cell.closest("table")===table)return cell;
  var row=target.closest("tr");
  return row&&row.closest("table")===table&&row.cells.length?row.cells[0]:null;
}
function gridFocus(table,cell){
  for(var c of table.querySelectorAll("[data-kly-grid-cell]")){
    if(c===cell)continue;
    c.removeAttribute("data-kly-grid-cell");
    c.setAttribute("tabindex","-1");
  }
  cell.setAttribute("tabindex","0");
  cell.setAttribute("data-kly-grid-cell","");
  cell.focus();
}
// The cell the Tab key reaches: the one focused last, or the first cell of the first row when that one is gone (a new result).
function gridEntry(table){
  if(table.querySelector("[data-kly-grid-cell]"))return;
  var rows=gridRows(table),first=rows.length?rows[0].cells[0]:null;
  if(!first)return;
  first.setAttribute("tabindex","0");
  first.setAttribute("data-kly-grid-cell","");
}
function gridKey(root,table,event){
  if(event.defaultPrevented||event.altKey||event.metaKey)return;
  var target=event.target instanceof Element?event.target:null;
  if(!target||!table.contains(target)||target.closest(GRID_TYPING))return;
  if((event.key==="ArrowLeft"||event.key==="ArrowRight")&&target.closest(GRID_OWN_ARROWS))return;
  if(event.ctrlKey&&event.key!=="Home"&&event.key!=="End")return;
  var cell=gridCellOf(table,target);
  if(!cell)return;
  var rows=gridRows(table),row=cell.parentElement,current=gridRowNumber(row,rows);
  var total=Number(table.getAttribute("aria-rowcount"))||rows.length;
  var height=row.getBoundingClientRect().height||36;
  var page=Math.max(1,Math.floor((root.clientHeight||height)/height)-1);
  var rtl=typeof getComputedStyle==="function"&&getComputedStyle(table).direction==="rtl";
  // Columns are counted as the eye sees them: a group header spans several, a header spans the rows of the levels of groups it has none for. Moving forward leaves a cell from its
  // last column, moving down from its last row.
  var slots=gridSlots(row),start=slots.indexOf(cell),width=Math.max(1,Number(cell.colSpan)||1);
  var inHead=row.parentElement&&String(row.parentElement.tagName||"").toUpperCase()==="THEAD";
  var height2=inHead?Math.max(1,Number(cell.rowSpan)||1):1;
  var forward=rtl?"ArrowLeft":"ArrowRight";
  var col=start<0?cell.cellIndex:(event.key===forward?start+width-1:start);
  var from=event.key==="ArrowDown"||event.key==="PageDown"?current+height2-1:current;
  var to=gridMove(event.key,{row:from,col:col},{rows:total,cols:Math.max(slots.length,row.cells.length),page:page},{rtl:rtl,ctrlKey:event.ctrlKey});
  if(!to)return;
  event.preventDefault();
  // End goes to the last cell of the row it lands on, which may have more or fewer cells (a footer label spans columns).
  var land=function(r){var s=gridSlots(r);if(s.length)gridFocus(table,s[event.key==="End"?s.length-1:Math.min(to.col,s.length-1)]);};
  var found=gridFindRow(table,to.row);
  if(found)return land(found);
  // A virtualized row outside the rendered window: scroll by the rows between, then wait for Virtualize to render it.
  root.scrollTop+=(to.row-current)*height;
  var tries=0;
  var look=function(){
    var r=gridFindRow(table,to.row);
    if(r)return land(r);
    if(++tries<30&&typeof requestAnimationFrame==="function")requestAnimationFrame(look);
  };
  if(typeof requestAnimationFrame==="function")requestAnimationFrame(look);
}
/* Cell editing of KlyDataListTable (EditMode, table[data-kly-edit]). An editable cell (td[data-kly-editable]) opens with Enter, F2 or a double click; the browser sends "kly-cell-edit" with
   start, commit or cancel and .NET draws or removes the editor ([data-kly-editor]). Inside an editor Escape cancels, Enter commits (and in cell mode moves down), Tab and Shift+Tab commit and
   open the next or previous editable cell (cell mode; in row mode Tab moves between the fields of the row), and in cell mode moving the focus to another element of the page commits. A field
   commits its value (a change event) before the commit is sent. The focus goes into the editor once it is drawn, and back to a cell once it is gone; a refused value keeps the editor and its focus. */
var EDIT_FOCUSABLE='[data-kly-edit-field],input:not([type=hidden]),select,textarea,button,[tabindex]:not([tabindex="-1"])';
var EDIT_ERROR="[data-slot=cell-edit-error],[data-slot=row-edit-error]";
var ROW_EDIT_BUTTONS="[data-slot=row-edit-save],[data-slot=row-edit-cancel]";
function editSend(cell,action){cell.dispatchEvent(new CustomEvent("kly-cell-edit",{bubbles:true,detail:{action:action}}));}
// Runs check on the next frames until it returns true (about five seconds at most): the editor comes and goes after a round trip to .NET.
function editWait(check){
  var tries=0;
  var look=function(){if(check()||++tries>=300)return;if(typeof requestAnimationFrame==="function")requestAnimationFrame(look);};
  if(typeof requestAnimationFrame==="function")requestAnimationFrame(look);
}
function editFocusField(cell){
  editWait(function(){
    var editor=cell.querySelector("[data-kly-editor]");
    if(!editor)return false;
    var field=editor.querySelector(EDIT_FOCUSABLE);
    if(field&&typeof field.focus==="function")field.focus();
    return true;
  });
}
function editStart(table,cell){
  if(!cell.hasAttribute("data-kly-editable")||cell.querySelector("[data-kly-editor]"))return false;
  gridFocus(table,cell);
  editSend(cell,"start");
  editFocusField(cell);
  return true;
}
function editCells(row){return row?Array.from(row.cells).filter(function(c){return c.hasAttribute("data-kly-editable");}):[];}
// The cell a commit moves to: down the same column, or the next or previous editable cell (on the next or previous row past the ends).
function editTarget(table,cell,move){
  var row=cell.parentElement,rows=gridRows(table).filter(function(r){return r.getAttribute("data-slot")==="row";}),at=rows.indexOf(row);
  if(move==="down"){var below=rows[at+1];if(!below)return null;var slots=gridSlots(row),col=slots.indexOf(cell),s=gridSlots(below);return s[Math.min(Math.max(col,0),s.length-1)]||null;}
  var step=move==="prev"?-1:1;
  for(var r=at;r>=0&&r<rows.length;r+=step){
    var cells=editCells(rows[r]);
    if(r===at){var i=cells.indexOf(cell);cells=step>0?cells.slice(i+1):cells.slice(0,Math.max(i,0)).reverse();}
    else if(step<0)cells=cells.slice().reverse();
    if(cells.length)return cells[0];
  }
  return null;
}
function editLeave(table,cell,action,move){
  var field=document.activeElement;
  if(action==="commit"&&field&&cell.contains(field)&&typeof field.dispatchEvent==="function"&&typeof Event==="function")field.dispatchEvent(new Event("change",{bubbles:true}));
  var target=move?editTarget(table,cell,move):null;
  // The message of a value refused before stays drawn until .NET answers (a round trip over a circuit): only a message drawn since this commit refuses it, and a cancel is never refused.
  var stale=cell.querySelector(EDIT_ERROR);
  editSend(cell,action);
  editWait(function(){
    var editor=cell.querySelector("[data-kly-editor]");
    if(editor){
      // A refused value: the message is drawn and the field stays where the user is.
      var error=action==="commit"?editor.querySelector(EDIT_ERROR):null;
      if(error&&error!==stale){var f=editor.querySelector(EDIT_FOCUSABLE);if(f&&!editor.contains(document.activeElement))f.focus();return true;}
      return false;
    }
    if(target&&target.isConnected!==false){
      if(move==="down")gridFocus(table,target);
      else if(!editStart(table,target))gridFocus(table,target);
    }else gridFocus(table,cell);
    return true;
  });
}
function editKey(table,event){
  var mode=table.getAttribute("data-kly-edit");
  if(!mode||event.defaultPrevented||event.altKey||event.metaKey||event.ctrlKey)return false;
  var target=event.target instanceof Element?event.target:null;
  var cell=target?target.closest("td"):null;
  if(!cell||cell.closest("table")!==table)return false;
  var editor=target.closest("[data-kly-editor]");
  if(!editor){
    if(target!==cell||(event.key!=="Enter"&&event.key!=="F2"))return false;
    if(!editStart(table,cell))return false;
  }else{
    // An open list (a select) keeps its keys.
    if(target.closest('[aria-expanded="true"],[role=listbox]'))return false;
    var row=mode==="row";
    if(event.key==="Escape")editLeave(table,row?editCells(cell.parentElement).find(function(c){return c.querySelector("[data-kly-editor]");})||cell:cell,"cancel",null);
    else if(event.key==="Enter"&&!event.shiftKey&&!target.closest("textarea,button"))editLeave(table,cell,"commit",row?null:"down");
    else if(event.key==="Tab"&&!row)editLeave(table,cell,"commit",event.shiftKey?"prev":"next");
    else return false;
  }
  event.preventDefault();
  if(typeof event.stopPropagation==="function")event.stopPropagation();
  return true;
}
function editWatch(root,table){
  root.addEventListener("dblclick",function(e){
    var t=table(),target=e.target instanceof Element?e.target:null;
    if(!t||!target||target.closest("[data-kly-editor]"))return;
    var cell=target.closest("td[data-kly-editable]");
    if(cell&&cell.closest("table")===t&&t.getAttribute("data-kly-edit"))editStart(t,cell);
  });
  // In cell mode, the focus moving to another element of the page commits the open cell (not a move inside it, nor into a popover of its field).
  root.addEventListener("focusout",function(e){
    var t=table(),target=e.target instanceof Element?e.target:null,next=e.relatedTarget instanceof Element?e.relatedTarget:null;
    if(!t||t.getAttribute("data-kly-edit")!=="cell"||!target||!next)return;
    var editor=target.closest("[data-kly-editor]"),cell=editor?editor.closest("td"):null;
    if(!cell||cell.contains(next)||next.closest("[popover]"))return;
    editSend(cell,"commit");
  });
  // Save and Cancel of an edited row are buttons that .NET answers: once the row is closed, the focus they held (lost with them) goes back to their cell, not to the page.
  root.addEventListener("click",function(e){
    var t=table(),target=e.target instanceof Element?e.target:null;
    var button=target?target.closest(ROW_EDIT_BUTTONS):null,cell=button?button.closest("td"):null;
    if(!t||!cell||cell.closest("table")!==t)return;
    editWait(function(){
      if(cell.parentElement&&cell.parentElement.querySelector("[data-kly-editor]"))return false;
      var active=document.activeElement;
      if(!active||active===document.body||active===button||active.isConnected===false)gridFocus(t,cell);
      return true;
    });
  });
}
var GRID_ROOTS=new WeakSet;
function gridNavigation(root){
  if(!root||GRID_ROOTS.has(root))return;
  GRID_ROOTS.add(root);
  var table=function(){return root.querySelector("table[data-kly-grid]");};
  var t=table();
  if(t)gridEntry(t);
  root.addEventListener("keydown",function(e){var t=table();if(t&&!editKey(t,e))gridKey(root,t,e);});
  editWatch(root,table);
  root.addEventListener("focusin",function(e){
    var t=table(),target=e.target instanceof Element?e.target:null;
    if(!t||!target||!t.contains(target))return;
    var cell=target.closest("td,th");
    // A click or Tab into a cell makes it the cell the Tab key comes back to.
    if(cell&&cell===target&&cell.closest("table")===t&&!cell.hasAttribute("data-kly-grid-cell"))gridFocus(t,cell);
  });
  if(typeof MutationObserver!=="undefined"){
    var queued=false;
    new MutationObserver(function(){
      if(queued)return;
      queued=true;
      var run=function(){queued=false;var t=table();if(t)gridEntry(t);};
      typeof requestAnimationFrame==="function"?requestAnimationFrame(run):run();
    }).observe(root,{childList:true,subtree:true});
  }
}
/* The window of a virtualized table that stops following a scroll (a workaround for Blazor 11's Virtualize; .NET 10 is not affected). When rows are appended while the viewport is at
   the end of the list (the infinite loader adds a page), Virtualize restores its scroll anchor and, from then on, takes every scroll for its own until a wheel, touch, pointer drag
   or key reaches the box: it marks the next scroll event as the one of its restore even when the restore did not move the box, and keeps its source on "restore". A scroll made by a
   script (focusTable, the grid keys, scrollIntoView, an assistive technology, a test that sets scrollTop) is then reported to .NET as a programmatic scroll, which Virtualize ignores,
   and its observer does not fire again while the spacer stays in view: the box stays blank where the rows should be, and the focus the rows held never comes back. Once a scroll has
   settled and a spacer of Virtualize still shows in the box, a wheel event of zero distance (it scrolls nothing) tells Virtualize the scroll was the user's: it observes its spacers
   again and renders the rows the viewport needs. When its state is not stale, the same event changes nothing. */
var VIRTUAL_SETTLE_MS=100,VIRTUAL_RETRY_MS=250,VIRTUAL_NUDGES=8;
var VIRTUAL_ROOTS=new WeakSet;
// A spacer of Virtualize (the first or last row of the body, which only reserves height) that shows in the visible part of the box.
function virtualSpacerShowing(root){
  var body=root.querySelector("tbody");
  if(!body)return false;
  var box=root.getBoundingClientRect();
  for(var spacer of [body.firstElementChild,body.lastElementChild]){
    if(!spacer||!spacer.hasAttribute("data-blazor-virtualize-reserved-height"))continue;
    var r=spacer.getBoundingClientRect();
    if(r.height>1&&Math.min(r.bottom,box.bottom)-Math.max(r.top,box.top)>1)return true;
  }
  return false;
}
function watchVirtualWindow(root){
  if(!root||VIRTUAL_ROOTS.has(root)||typeof setTimeout!=="function")return;
  VIRTUAL_ROOTS.add(root);
  var timer=null,nudges=0;
  var check=function(){
    timer=null;
    if(!root.isConnected||!virtualSpacerShowing(root))return;
    root.dispatchEvent(typeof WheelEvent==="function"?new WheelEvent("wheel",{deltaX:0,deltaY:0}):new Event("wheel"));
    // The rows come after a round trip to .NET (Blazor Server) or after an anchor restore still on its way: look again a few times while the spacer shows.
    if(++nudges<VIRTUAL_NUDGES)timer=setTimeout(check,VIRTUAL_RETRY_MS);
  };
  root.addEventListener("scroll",function(){
    nudges=0;
    if(timer!==null)clearTimeout(timer);
    timer=setTimeout(check,VIRTUAL_SETTLE_MS);
  },{passive:true});
}
// Klyroo.tools.keepVirtualFocus: the focus a row takes with it when it scrolls out of the window comes back with the row, and the window follows every scroll.
function keepVirtualTable(root){
  G(root);
  watchVirtualWindow(root);
}
function Ft(t){registerRowEvents(t),t.addEventListener("enhancedload",At),J()}function Nt(){typeof globalThis.Blazor?.registerCustomEventType==="function"&&registerRowEvents(globalThis.Blazor)}function Dt(t){registerRowEvents(t)}export{Dt as afterStarted,Ft as afterWebStarted,Nt as beforeStart,rowActivation,gridMove,gridNavigation,watchVirtualWindow};
