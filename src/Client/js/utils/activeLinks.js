/**
 * Highlights links to the page being viewed: adds the "active" class and aria-current="page".
 * Only links without a #section count, so on faq.html the "FAQ" link is active but "faq.html#refund" is not.
 */

function currentPageName() {
  const name = window.location.pathname.split('/').pop();
  return (name || 'index.html').toLowerCase();
}

/**
 * @param {ParentNode} [root]
 * @param {string} [selector] links to check
 */
export function markActiveLinks(root = document, selector = '.navbar .nav-link, .footer-nav-link') {
  const current = currentPageName();
  root.querySelectorAll(selector).forEach((link) => {
    const href = link.getAttribute('href');
    if (!href) return;
    const url = new URL(href, window.location.href);
    const linkPage = (url.pathname.split('/').pop() || 'index.html').toLowerCase();
    const isActive = linkPage === current && !url.hash;
    link.classList.toggle('active', isActive);
    if (isActive) {
      link.setAttribute('aria-current', 'page');
    } else {
      link.removeAttribute('aria-current');
    }
  });
}
