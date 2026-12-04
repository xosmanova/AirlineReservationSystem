/**
 * SkyReserve - Airport Autocomplete Component
 * Accessible debounced search for airports with keyboard navigation and alias support.
 */

import { http } from '../api/http.js';
import { API_CONFIG } from '../api/config.js';
import { i18n } from '../utils/i18n.js';

export class AirportAutocomplete {
  /**
   * @param {HTMLInputElement} inputEl
   * @param {HTMLInputElement} hiddenIdEl
   * @param {object} options
   */
  constructor(inputEl, hiddenIdEl, options = {}) {
    this.input = inputEl;
    this.hiddenId = hiddenIdEl;
    this.options = {
      placeholder: i18n.t('autocomplete.placeholder'),
      onSelect: null,
      ...options
    };

    this.selectedAirport = null;
    this.items = [];
    this.focusedIndex = -1;
    this.debounceTimer = null;

    this.init();
  }

  init() {
    this.setupWrapperAndDropdown();
    this.bindEvents();
  }

  setupWrapperAndDropdown() {
    // Wrap input in autocomplete-wrapper if not already wrapped
    let wrapper = this.input.parentElement;
    if (!wrapper.classList.contains('autocomplete-wrapper')) {
      wrapper = document.createElement('div');
      wrapper.className = 'autocomplete-wrapper';
      this.input.parentNode.insertBefore(wrapper, this.input);
      wrapper.appendChild(this.input);
    }
    this.wrapper = wrapper;

    // Dropdown container
    this.dropdown = document.createElement('ul');
    this.dropdown.className = 'autocomplete-dropdown';
    this.dropdown.setAttribute('role', 'listbox');
    this.dropdown.id = `autocomplete-list-${Math.random().toString(36).substr(2, 9)}`;
    this.wrapper.appendChild(this.dropdown);

    // Setup ARIA attributes on input
    this.input.setAttribute('role', 'combobox');
    this.input.setAttribute('aria-autocomplete', 'list');
    this.input.setAttribute('aria-expanded', 'false');
    this.input.setAttribute('aria-owns', this.dropdown.id);
  }

  bindEvents() {
    // Input listener with 250ms debounce
    this.input.addEventListener('input', () => {
      clearTimeout(this.debounceTimer);
      const query = this.input.value.trim();

      // Clear hidden id if user modified text
      this.hiddenId.value = '';
      this.selectedAirport = null;

      if (query.length === 0) {
        this.fetchAirports(''); // show default popular airports
        return;
      }

      this.debounceTimer = setTimeout(() => {
        this.fetchAirports(query);
      }, 250);
    });

    // Focus shows initial airports
    this.input.addEventListener('focus', () => {
      if (!this.dropdown.classList.contains('is-open')) {
        this.fetchAirports(this.input.value.trim());
      }
    });

    // Keyboard navigation
    this.input.addEventListener('keydown', (e) => {
      if (!this.dropdown.classList.contains('is-open')) {
        if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
          this.fetchAirports(this.input.value.trim());
          e.preventDefault();
        }
        return;
      }

      switch (e.key) {
        case 'ArrowDown':
          e.preventDefault();
          this.moveFocus(1);
          break;
        case 'ArrowUp':
          e.preventDefault();
          this.moveFocus(-1);
          break;
        case 'Enter':
          e.preventDefault();
          if (this.focusedIndex >= 0 && this.focusedIndex < this.items.length) {
            this.selectAirport(this.items[this.focusedIndex]);
          }
          break;
        case 'Escape':
          e.preventDefault();
          this.closeDropdown();
          break;
      }
    });

    // Click outside closes dropdown
    document.addEventListener('click', (e) => {
      if (!this.wrapper.contains(e.target)) {
        this.closeDropdown();
      }
    });
  }

  async fetchAirports(searchQuery) {
    try {
      this.showLoading();
      const url = searchQuery
        ? `${API_CONFIG.ENDPOINTS.AIRPORTS}?search=${encodeURIComponent(searchQuery)}`
        : API_CONFIG.ENDPOINTS.AIRPORTS;

      const data = await http.get(url);
      this.items = Array.isArray(data) ? data : [];
      this.renderDropdown();
    } catch {
      this.items = [];
      this.renderDropdown();
    }
  }

  showLoading() {
    this.dropdown.innerHTML = `<div class="autocomplete-message">${escapeHtml(i18n.t('autocomplete.searching'))}</div>`;
    this.openDropdown();
  }

  renderDropdown() {
    this.dropdown.innerHTML = '';
    this.focusedIndex = -1;

    if (this.items.length === 0) {
      this.dropdown.innerHTML = `<div class="autocomplete-message">${escapeHtml(i18n.t('autocomplete.noResults'))}</div>`;
      this.openDropdown();
      return;
    }

    const excludeIdVal = typeof this.options.excludeId === 'function' 
      ? this.options.excludeId() 
      : this.options.excludeId;

    this.items.forEach((airport, idx) => {
      const isExcluded = excludeIdVal && (airport.id === parseInt(excludeIdVal, 10));
      const li = document.createElement('li');
      li.className = `autocomplete-item${isExcluded ? ' is-excluded' : ''}`;
      li.setAttribute('role', 'option');
      li.id = `${this.dropdown.id}-item-${idx}`;

      if (isExcluded) {
        li.setAttribute('aria-disabled', 'true');
        li.title = i18n.t('autocomplete.sameAirport');
        li.style.opacity = '0.45';
        li.style.cursor = 'not-allowed';
      }

      li.innerHTML = `
        <div class="autocomplete-item-main">
          <span class="airport-code-badge">${escapeHtml(airport.iataCode)}</span>
          <div class="airport-text">
            <span class="airport-city">${escapeHtml(airport.city)} ${isExcluded ? `<small style="color: #ef4444; font-size: 11px; margin-left: 6px;">${escapeHtml(i18n.t('autocomplete.sameCity'))}</small>` : ''}</span>
            <span class="airport-name">${escapeHtml(airport.name)}</span>
          </div>
        </div>
        <span class="airport-country">${escapeHtml(airport.country)}</span>
      `;

      li.addEventListener('click', (e) => {
        if (isExcluded) {
          e.preventDefault();
          e.stopPropagation();
          return;
        }
        this.selectAirport(airport);
      });

      this.dropdown.appendChild(li);
    });

    this.openDropdown();
  }

  openDropdown() {
    this.dropdown.classList.add('is-open');
    this.input.setAttribute('aria-expanded', 'true');
  }

  closeDropdown() {
    this.dropdown.classList.remove('is-open');
    this.input.setAttribute('aria-expanded', 'false');
    this.focusedIndex = -1;
  }

  moveFocus(direction) {
    const listItems = this.dropdown.querySelectorAll('.autocomplete-item');
    if (listItems.length === 0) return;

    if (this.focusedIndex >= 0 && listItems[this.focusedIndex]) {
      listItems[this.focusedIndex].classList.remove('is-focused');
    }

    this.focusedIndex += direction;
    if (this.focusedIndex < 0) {
      this.focusedIndex = listItems.length - 1;
    } else if (this.focusedIndex >= listItems.length) {
      this.focusedIndex = 0;
    }

    const currentItem = listItems[this.focusedIndex];
    if (currentItem) {
      currentItem.classList.add('is-focused');
      currentItem.scrollIntoView({ block: 'nearest' });
      this.input.setAttribute('aria-activedescendant', currentItem.id);
    }
  }

  selectAirport(airport) {
    if (!airport) return;
    const excludeIdVal = typeof this.options.excludeId === 'function' 
      ? this.options.excludeId() 
      : this.options.excludeId;
    if (excludeIdVal && airport.id === parseInt(excludeIdVal, 10)) {
      return;
    }
    this.selectedAirport = airport;
    this.input.value = `${airport.city} (${airport.iataCode})`;
    this.hiddenId.value = airport.id;
    this.closeDropdown();

    if (typeof this.options.onSelect === 'function') {
      this.options.onSelect(airport);
    }
  }

  setAirport(airport) {
    if (!airport) {
      this.clear();
      return;
    }
    this.selectAirport(airport);
  }

  getAirport() {
    return this.selectedAirport;
  }

  clear() {
    this.selectedAirport = null;
    this.input.value = '';
    this.hiddenId.value = '';
    this.closeDropdown();
  }
}

function escapeHtml(str) {
  if (!str) return '';
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}
