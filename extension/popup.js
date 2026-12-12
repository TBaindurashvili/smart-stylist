// Shows what the app said about the product page in the active tab: verdict first (docs/DESIGN.md, Extension popup).
const APP = 'http://localhost:5227';
const result = document.getElementById('result');
const status = document.getElementById('status');
const saveButton = document.getElementById('save');

const TAGS = { BuyNow: 'Buy now', Wait: 'Wait', Unverified: 'Checking again', StillLearning: 'Still learning', FakeSale: 'Not a real sale' };

function element(tag, className, text) {
  const node = document.createElement(tag);
  if (className) {
    node.className = className;
  }

  if (text !== undefined) {
    node.textContent = text;
  }

  return node;
}

// "$78", "£95.50": the same short money as the app.
function money(amount, currency) {
  try {
    return new Intl.NumberFormat('en', { style: 'currency', currency, minimumFractionDigits: Number.isInteger(amount) ? 0 : 2 }).format(amount);
  } catch {
    return `${amount} ${currency}`;
  }
}

function verdictBox(capture) {
  const box = element('section', 'verdict');
  if (capture.verdict) {
    box.append(element('span', `tag ${capture.verdict}`, TAGS[capture.verdict] ?? capture.verdict));
  }

  if (capture.headline) {
    box.append(element('p', 'headline', `${capture.headline}.`));
  }

  // From the lowest price seen to the usual price, with a mark at today's price.
  const low = capture.lowestPrice;
  const usual = capture.usualPrice;
  if (low != null && usual != null && usual > low) {
    const track = element('div', 'track');
    const mark = element('span', 'mark');
    mark.style.left = `${Math.min(100, Math.max(0, ((capture.price - low) / (usual - low)) * 100))}%`;
    track.append(mark);
    const ends = element('div', 'ends');
    ends.append(element('span', '', `low ${money(low, capture.currency)}`), element('span', '', `usual ${money(usual, capture.currency)}`));
    box.append(track, ends);
  }

  return box;
}

function product(capture) {
  const block = element('section');
  block.append(element('div', 'brand', capture.shop), element('div', 'name', capture.title));
  const price = element('div', 'price', money(capture.price, capture.currency));
  if (capture.listPrice && capture.listPrice > capture.price) {
    price.append(element('span', 'was', money(capture.listPrice, capture.currency)));
  }

  block.append(price);
  return block;
}

function sizes(list) {
  // One size can appear once per colour; it counts as available if any colour has it.
  const available = new Map();
  for (const size of list) {
    available.set(size.label, available.get(size.label) || size.inStock !== false);
  }

  const block = element('section');
  block.append(element('p', 'muted', 'Sizes'));
  const items = element('ul');
  for (const [label, inStock] of available) {
    items.append(element('li', inStock ? '' : 'out', label));
  }

  block.append(items);
  return block;
}

function show(capture) {
  result.replaceChildren();
  status.textContent = '';
  switch (capture?.status) {
    case 'Saved': {
      status.textContent = 'Price saved';
      result.append(verdictBox(capture), product(capture));
      if (capture.sizes?.length) {
        result.append(sizes(capture.sizes));
      }

      if (capture.productId) {
        const open = element('a', 'button', 'Open in Wearworth');
        open.href = `${APP}/items/${capture.productId}`;
        open.target = '_blank';
        result.append(open);
      }

      break;
    }
    case 'NoPrice':
      result.append(element('p', '', `This ${capture.shop} page has no price we can read, so nothing was saved.`));
      break;
    case 'Refused':
      result.append(element('p', '', 'The price on this page looked wrong (for example a sold-out placeholder), so it was not saved.'));
      break;
    case 'UnknownShop':
      result.append(element('p', '', 'This shop is not one we follow yet, so nothing was saved.'));
      break;
    case 'Offline':
      result.append(element('p', '', capture.detail ?? 'Wearworth is not running on this computer, so nothing was saved.'));
      break;
    default:
      result.append(element('p', 'muted', 'Open a product page on one of your shops and its price is saved and judged here.'));
  }
}

async function activeTab() {
  const [tab] = await chrome.tabs.query({ active: true, currentWindow: true });
  return tab;
}

async function refresh() {
  const tab = await activeTab();
  const key = `tab-${tab.id}`;
  const stored = await chrome.storage.session.get(key);
  show(stored[key]?.url === tab.url ? stored[key] : undefined);
}

saveButton.addEventListener('click', async () => {
  const tab = await activeTab();
  try {
    await chrome.tabs.sendMessage(tab.id, { type: 'capture-now' });
  } catch {
    show(undefined);
  }
});

chrome.storage.session.onChanged.addListener(refresh);
refresh();

// The shared key the app checks on every save (Captures:ApiKey); kept only in this browser.
const keyInput = document.getElementById('key');
chrome.storage.local.get('captureKey').then(({ captureKey }) => {
  keyInput.value = captureKey ?? '';
  // Open the settings straight away when there is no key yet: nothing can be saved without it.
  keyInput.closest('details').open = !captureKey;
});
keyInput.addEventListener('change', () => chrome.storage.local.set({ captureKey: keyInput.value.trim() }));
