function debug(msg) {
    console.log('[DEBUG]', msg);
    const panel = document.getElementById('debugPanel');
    const info = document.getElementById('debugInfo');
    if (panel && info) {
        panel.classList.remove('hidden');
        info.textContent += msg + '\n';
    }
}

// Main Application
class MachineInventoryApp {
    constructor() {
        debug('Constructor called');

        this.state = {
            machines: [],
            pagination: { page: 1, pageSize: 12, totalCount: 0, totalPages: 1 },
            filters: { search: '', typeId: '', brandId: '' },
            lookups: { types: [], brands: [] },
            viewMode: 'grid',
            loading: false,
            editingId: null,
            deletingMachine: null
        };

        this.searchTimer = null;

        // Brand logo configuration
        this.brandLogos = {
            'suki': '/images/brands/suki.png',
            'juki': '/images/brands/juki.png',
            'brother': '/images/brands/Brother.jfif',
            'singer': '/images/brands/Singer.png',
            'pegasus': '/images/brands/pegasus.png',
            'pfaff': '/images/brands/pfaff-logo.png',
            'yamato': '/images/brands/yamato-logo.jpg',
            'unisun': '/images/brands/unisun.png',
            'king tex': '/images/brands/kingtex.png',
            'kingtex': '/images/brands/kingtex.png',
            'kansai': '/images/brands/kansai-logo.png',
            'siruba': '/images/brands/Siruba.png',
            'typical': '/images/brands/typical-logo.png',
            'jack': '/images/brands/jack-logo.png',
        };

        this.brandColors = ['blue', 'purple', 'indigo', 'teal', 'orange', 'pink', 'red', 'green', 'yellow', 'cyan'];
    }

    getBrandLogoHtml(brandName, size = 'medium') {
        const brand = (brandName || '').toString().toLowerCase().trim();

        const sizes = {
            small: { container: 'w-10 h-10', img: 'w-8 h-8', icon: 'text-lg' },
            medium: { container: 'w-20 h-20', img: 'w-16 h-16', icon: 'text-3xl' },
            large: { container: 'w-24 h-24', img: 'w-20 h-20', icon: 'text-4xl' }
        };

        const s = sizes[size] || sizes.medium;
        const logoPath = this.brandLogos[brand];

        if (logoPath) {
            return `
                <div class="${s.container} rounded-2xl flex items-center justify-center shadow-inner bg-white overflow-hidden">
                    <img src="${logoPath}" 
                         alt="${this.escapeHtml(brandName)}" 
                         class="${s.img} object-contain"
                         onerror="this.style.display='none'; this.nextElementSibling.style.display='flex';">
                    <div class="hidden ${s.container} bg-gray-100 items-center justify-center">
                        <i class="fas fa-industry ${s.icon} text-gray-400"></i>
                    </div>
                </div>
            `;
        } else {
            const brandId = this.state.lookups.brands.find(b =>
                (b.name || b.Name || '').toLowerCase() === brand
            )?.id || 0;
            const colorIndex = brandId % this.brandColors.length;
            const color = this.brandColors[colorIndex];
            const initial = brand.charAt(0).toUpperCase() || '?';

            return `
                <div class="${s.container} bg-${color}-100 rounded-2xl flex items-center justify-center shadow-inner">
                    <span class="text-${color}-600 font-bold ${size === 'small' ? 'text-lg' : 'text-2xl'}">${initial}</span>
                </div>
            `;
        }
    }

    async init() {
        debug('Init started');
        try {
            this.bindEvents();
            await this.loadLookups();
            await this.loadMachines();
            debug('Init completed successfully');
        } catch (err) {
            debug('Init error: ' + err.message);
            console.error('Initialization error:', err);
        }
    }

    bindEvents() {
        debug('Binding events');

        const searchInput = document.getElementById('searchInput');
        const filterType = document.getElementById('filterType');
        const filterBrand = document.getElementById('filterBrand');
        const btnPrev = document.getElementById('btnPrev');
        const btnNext = document.getElementById('btnNext');

        if (searchInput) {
            searchInput.addEventListener('input', (e) => {
                clearTimeout(this.searchTimer);
                this.searchTimer = setTimeout(() => {
                    this.state.filters.search = e.target.value;
                    this.state.pagination.page = 1;
                    this.loadMachines();
                }, 300);
            });
        }

        if (filterType) {
            filterType.addEventListener('change', (e) => {
                this.state.filters.typeId = e.target.value;
                this.state.pagination.page = 1;
                this.loadMachines();
            });
        }

        if (filterBrand) {
            filterBrand.addEventListener('change', (e) => {
                this.state.filters.brandId = e.target.value;
                this.state.pagination.page = 1;
                this.loadMachines();
            });
        }

        // Bind pagination buttons
        if (btnPrev) {
            btnPrev.addEventListener('click', () => this.prevPage());
        }
        if (btnNext) {
            btnNext.addEventListener('click', () => this.nextPage());
        }
    }
    async loadLookups() {
        debug('Loading lookups...');
        try {
            const [typesRes, brandsRes] = await Promise.all([
                fetch('/api/machine-types/lookup'),
                fetch('/api/machine-brands/lookup')
            ]);

            debug('Types response: ' + typesRes.status);
            debug('Brands response: ' + brandsRes.status);

            if (!typesRes.ok) throw new Error('Types API failed: ' + typesRes.status);
            if (!brandsRes.ok) throw new Error('Brands API failed: ' + brandsRes.status);

            this.state.lookups.types = await typesRes.json();
            this.state.lookups.brands = await brandsRes.json();

            debug('Types loaded: ' + this.state.lookups.types.length);
            debug('Brands loaded: ' + this.state.lookups.brands.length);

            this.populateSelect('filterType', this.state.lookups.types, 'All Types');
            this.populateSelect('filterBrand', this.state.lookups.brands, 'All Brands');
            this.populateSelect('inputType', this.state.lookups.types, 'Select Type');
            this.populateSelect('inputBrand', this.state.lookups.brands, 'Select Brand');

            document.getElementById('statTypes').textContent = this.state.lookups.types.length;
            document.getElementById('statBrands').textContent = this.state.lookups.brands.length;

        } catch (error) {
            debug('Lookup error: ' + error.message);
            this.showToast('Failed to load filters: ' + error.message, 'error');
        }
    }

    populateSelect(elementId, items, defaultText) {
        const select = document.getElementById(elementId);
        if (!select) {
            debug('Select not found: ' + elementId);
            return;
        }

        const currentValue = select.value;
        select.innerHTML = `<option value="">${defaultText}</option>`;

        items.forEach(item => {
            const id = item.id || item.Id || item.typeId || item.TypeId || item.brandId || item.BrandId;
            const name = item.name || item.Name || item.typeName || item.TypeName || item.brandName || item.BrandName;

            const option = document.createElement('option');
            option.value = id;
            option.textContent = name;
            select.appendChild(option);
        });

        if (currentValue) select.value = currentValue;
    }

    async loadMachines() {
        if (this.state.loading) return;

        this.state.loading = true;
        this.showLoading(true);
        this.hideError();

        try {
            const params = new URLSearchParams({
                page: this.state.pagination.page,
                pageSize: this.state.pagination.pageSize
            });

            if (this.state.filters.search) params.append('searchTerm', this.state.filters.search);
            if (this.state.filters.typeId) params.append('typeId', this.state.filters.typeId);
            if (this.state.filters.brandId) params.append('brandId', this.state.filters.brandId);

            debug('Fetching: /api/machines?' + params.toString());

            const response = await fetch(`/api/machines?${params}`);

            debug('Response status: ' + response.status);

            if (!response.ok) {
                const errorText = await response.text();
                debug('Error response: ' + errorText);
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }

            const data = await response.json();
            debug('Full data received: ' + JSON.stringify(data));

            this.state.machines = data.items || data.Items || [];

            // FIXED: Better pagination data extraction with proper fallbacks
            const totalCount = parseInt(data.totalCount || data.TotalCount || 0);
            const pageSize = this.state.pagination.pageSize;
            const calculatedTotalPages = Math.max(1, Math.ceil(totalCount / pageSize));
            const currentPage = parseInt(data.page || data.Page || this.state.pagination.page);

            this.state.pagination = {
                page: currentPage,
                pageSize: pageSize,
                totalCount: totalCount,
                totalPages: parseInt(data.totalPages || data.TotalPages || calculatedTotalPages)
            };

            debug(`Updated pagination: Page ${this.state.pagination.page} of ${this.state.pagination.totalPages}, Total: ${this.state.pagination.totalCount}`);

            this.render();
            this.updateStats();

        } catch (error) {
            debug('Load error: ' + error.message);
            this.showError(error.message);
        } finally {
            this.state.loading = false;
            this.showLoading(false);
        }
    }

    render() {
        const { machines, pagination, viewMode } = this.state;

        const hasData = machines.length > 0;
        const emptyState = document.getElementById('emptyState');
        const gridView = document.getElementById('gridView');
        const listView = document.getElementById('listView');
        const paginationEl = document.getElementById('pagination');

        if (emptyState) emptyState.classList.toggle('hidden', hasData);
        if (gridView) gridView.classList.toggle('hidden', !hasData || viewMode !== 'grid');
        if (listView) listView.classList.toggle('hidden', !hasData || viewMode !== 'list');
        if (paginationEl) paginationEl.classList.toggle('hidden', !hasData);

        if (!hasData) return;

        const isGrid = viewMode === 'grid';
        const viewIcon = document.getElementById('viewIcon');
        const viewText = document.getElementById('viewText');
        if (viewIcon) viewIcon.className = `fas ${isGrid ? 'fa-list' : 'fa-th-large'} text-slate-400 group-hover:text-indigo-600`;
        if (viewText) viewText.textContent = isGrid ? 'List' : 'Grid';

        if (viewMode === 'grid') {
            this.renderGrid();
        } else {
            this.renderList();
        }

        // Calculate pagination values
        const start = pagination.totalCount > 0 ? (pagination.page - 1) * pagination.pageSize + 1 : 0;
        const end = Math.min(pagination.page * pagination.pageSize, pagination.totalCount);

        // Update pagination display
        const pageStart = document.getElementById('pageStart');
        const pageEnd = document.getElementById('pageEnd');
        const pageTotal = document.getElementById('pageTotal');
        const currentPage = document.getElementById('currentPage');
        const totalPages = document.getElementById('totalPages');
        const btnPrev = document.getElementById('btnPrev');
        const btnNext = document.getElementById('btnNext');

        if (pageStart) pageStart.textContent = start;
        if (pageEnd) pageEnd.textContent = end;
        if (pageTotal) pageTotal.textContent = pagination.totalCount.toLocaleString();
        if (currentPage) currentPage.textContent = pagination.page;
        if (totalPages) totalPages.textContent = pagination.totalPages;

        // FIXED: Proper button state handling
        //if (btnPrev) {
        //    const canGoPrev = pagination.page > 1 && !this.state.loading;
        //    btnPrev.disabled = !canGoPrev;
        //    // Remove onclick and use event listener instead to avoid conflicts
        //    btnPrev.onclick = canGoPrev ? () => this.prevPage() : null;
        //}

        //if (btnNext) {
        //    const canGoNext = pagination.page < pagination.totalPages && !this.state.loading;
        //    btnNext.disabled = !canGoNext;
        //    // Remove onclick and use event listener instead to avoid conflicts
        //    btnNext.onclick = canGoNext ? () => this.nextPage() : null;
        //}

        if (btnPrev) {
            const canGoPrev = pagination.page > 1 && !this.state.loading;
            btnPrev.disabled = !canGoPrev;
            if (canGoPrev) {
                btnPrev.classList.remove('opacity-40', 'cursor-not-allowed');
            } else {
                btnPrev.classList.add('opacity-40', 'cursor-not-allowed');
            }
        }

        if (btnNext) {
            const canGoNext = pagination.page < pagination.totalPages && !this.state.loading;
            btnNext.disabled = !canGoNext;
            if (canGoNext) {
                btnNext.classList.remove('opacity-40', 'cursor-not-allowed');
            } else {
                btnNext.classList.add('opacity-40', 'cursor-not-allowed');
            }
        }
    }

    renderGrid() {
        const container = document.getElementById('gridView');
        if (!container) return;

        container.innerHTML = this.state.machines.map(m => {
            const id = m.machineId ?? m.MachineId;
            const tag = m.machineTagno || m.MachineTagno || '-';
            const model = m.machineModel || m.MachineModel || '-';
            const type = m.typeName || m.TypeName || 'Unknown';
            const brand = m.brandName || m.BrandName || 'Unknown';
            const brandLogoHtml = this.getBrandLogoHtml(brand, 'medium');

            return `
                <div class="group bg-white rounded-xl border border-slate-200 shadow-sm hover:shadow-xl hover:border-indigo-300 transition-all duration-300 overflow-hidden">
                    <div class="h-32 bg-gradient-to-br from-slate-100 to-slate-200 relative overflow-hidden">
                        <div class="absolute inset-0 flex items-center justify-center">
                            ${brandLogoHtml}
                        </div>
                        <div class="absolute top-3 right-3">
                            <span class="px-2.5 py-1 bg-white/90 backdrop-blur text-xs font-semibold text-slate-700 rounded-lg shadow-sm border border-slate-200">
                                ${this.escapeHtml(brand)}
                            </span>
                        </div>
                       
                    </div>
                    <div class="p-5">
                        <h3 class="font-bold text-slate-900 text-lg mb-1 truncate" title="${this.escapeHtml(tag)}">${this.escapeHtml(type)}</h3>
                        <p class="text-xs text-slate-400 font-mono mb-3">ID: ${id}</p>

                        <div class="space-y-1.5 text-sm text-slate-600 mb-4">
                            <div class="flex items-center gap-2">
                                <i class="fas fa-hashtag text-slate-400 w-4"></i>
                                <span class="truncate">${this.escapeHtml(model)}</span>
                            </div>
                            <div class="flex items-center gap-2">
                                <i class="fas fa-tag text-slate-400 w-4"></i>
                                <span class="truncate">${this.escapeHtml(tag)}</span>
                            </div>
                        </div>

                        <div class="flex gap-2 pt-4 border-t border-slate-100">
                            <button onclick="window.machineApp.editMachine(${id})"
                                    class="flex-1 flex items-center justify-center gap-1.5 px-3 py-2 text-sm font-medium text-indigo-600 bg-indigo-50 hover:bg-indigo-100 rounded-lg transition-colors">
                                <i class="fas fa-pen-to-square"></i>
                                Edit
                            </button>
                            <button onclick="window.machineApp.showCard(${id})"
                                    class="flex items-center justify-center px-3 py-2 text-sm font-medium text-emerald-600 bg-emerald-50 hover:bg-emerald-100 rounded-lg transition-colors"
                                    title="View Card">
                                <i class="fas fa-id-card"></i>
                            </button>
                            <button onclick="window.machineApp.promptDelete(${id})"
                                    class="flex items-center justify-center px-3 py-2 text-sm font-medium text-red-600 bg-red-50 hover:bg-red-100 rounded-lg transition-colors"
                                    title="Delete">
                                <i class="fas fa-trash-can"></i>
                            </button>
                        </div>
                    </div>
                </div>
            `;
        }).join('');
    }

    renderList() {
        const tbody = document.getElementById('listBody');
        if (!tbody) return;

        tbody.innerHTML = this.state.machines.map(m => {
            const id = m.machineId ?? m.MachineId;
            const model = m.machineModel || m.MachineModel || '-';
            const tag = m.machineTagno || m.MachineTagno || '-';
            const type = m.typeName || m.TypeName || 'Unknown';
            const brand = m.brandName || m.BrandName || 'Unknown';
            const brandLogoHtml = this.getBrandLogoHtml(brand, 'small');

            return `
                <tr class="hover:bg-slate-50 transition-colors group">
                    <td class="px-6 py-4">
                        <div class="flex items-center gap-3">
                            ${brandLogoHtml}
                            <div>
                                <p class="font-semibold text-slate-900">${this.escapeHtml(tag)}</p>
                                <p class="text-xs text-slate-500 font-mono">ID: ${id}</p>
                            </div>
                        </div>
                    </td>
                    <td class="px-6 py-4">
                        <div class="text-sm text-slate-600 space-y-0.5">
                            <div><span class="text-slate-400">Model:</span> ${this.escapeHtml(model)}</div>
                            <div><span class="text-slate-400">Tag:</span> ${this.escapeHtml(tag)}</div>
                        </div>
                    </td>
                    <td class="px-6 py-4">
                        <span class="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-medium bg-purple-100 text-purple-700">
                            ${this.escapeHtml(type)}
                        </span>
                    </td>
                    <td class="px-6 py-4">
                        <span class="inline-flex items-center px-2.5 py-1 rounded-full text-xs font-medium bg-blue-100 text-blue-700">
                            ${this.escapeHtml(brand)}
                        </span>
                    </td>
                    <td class="px-6 py-4 text-right">
                        <div class="flex items-center justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                            <button onclick="window.machineApp.editMachine(${id})"
                                    class="p-2 text-indigo-600 hover:bg-indigo-50 rounded-lg transition-colors" title="Edit">
                                <i class="fas fa-pen-to-square"></i>
                            </button>
                            <button onclick="window.machineApp.showCard(${id})"
                                    class="p-2 text-emerald-600 hover:bg-emerald-50 rounded-lg transition-colors" title="Card">
                                <i class="fas fa-id-card"></i>
                            </button>
                            <button onclick="window.machineApp.promptDelete(${id})"
                                    class="p-2 text-red-600 hover:bg-red-50 rounded-lg transition-colors" title="Delete">
                                <i class="fas fa-trash-can"></i>
                            </button>
                        </div>
                    </td>
                </tr>
            `;
        }).join('');
    }

    updateStats() {
        document.getElementById('statTotal').textContent = this.state.pagination.totalCount.toLocaleString();
        document.getElementById('statPage').textContent = this.state.machines.length;
    }

    toggleView() {
        this.state.viewMode = this.state.viewMode === 'grid' ? 'list' : 'grid';
        this.render();
    }

    resetFilters() {
        document.getElementById('searchInput').value = '';
        document.getElementById('filterType').value = '';
        document.getElementById('filterBrand').value = '';

        this.state.filters = { search: '', typeId: '', brandId: '' };
        this.state.pagination.page = 1;
        this.loadMachines();
    }

    // FIXED: Added debug logging and ensured proper page navigation
    prevPage() {
        debug('prevPage called, current page: ' + this.state.pagination.page);
        if (this.state.pagination.page > 1) {
            this.state.pagination.page--;
            this.loadMachines();
        } else {
            debug('Cannot go to previous page: already on page 1');
        }
    }

    nextPage() {
        debug('nextPage called, current page: ' + this.state.pagination.page + ', total pages: ' + this.state.pagination.totalPages);
        if (this.state.pagination.page < this.state.pagination.totalPages) {
            this.state.pagination.page++;
            this.loadMachines();
        } else {
            debug('Cannot go to next page: already on last page');
        }
    }

    openModal(machineId = null) {
        debug('Opening modal, machineId: ' + machineId);
        this.state.editingId = machineId;

        const modal = document.getElementById('machineModal');
        const overlay = document.getElementById('modalOverlay');

        if (!modal || !overlay) {
            debug('Modal elements not found!');
            return;
        }

        document.getElementById('modalTitle').textContent = machineId ? 'Edit Machine' : 'Add Machine';
        document.getElementById('submitText').textContent = machineId ? 'Update' : 'Save Machine';

        if (machineId) {
            const machine = this.state.machines.find(m => (m.machineId ?? m.MachineId) === machineId);
            if (machine) {
                document.getElementById('inputName').value = machine.machineName || machine.MachineName || '';
                document.getElementById('inputType').value = machine.typeId || machine.TypeId || '';
                document.getElementById('inputBrand').value = machine.brandId || machine.BrandId || '';
                document.getElementById('inputModel').value = machine.machineModel || machine.MachineModel || '';
                document.getElementById('inputTag').value = machine.machineTagno || machine.MachineTagno || '';
            }
        } else {
            document.getElementById('inputName').value = '';
            document.getElementById('inputType').value = '';
            document.getElementById('inputBrand').value = '';
            document.getElementById('inputModel').value = '';
            document.getElementById('inputTag').value = '';
        }

        overlay.classList.remove('hidden');
        modal.classList.remove('hidden');
        debug('Modal opened');
    }

    closeModal() {
        document.getElementById('modalOverlay').classList.add('hidden');
        document.getElementById('machineModal').classList.add('hidden');
        document.getElementById('deleteModal').classList.add('hidden');
        document.getElementById('cardModal').classList.add('hidden');
        this.state.editingId = null;
    }

    editMachine(id) {
        this.openModal(id);
    }

    async save(event) {
        event.preventDefault();
        debug('Save called');

        const submitBtn = document.getElementById('btnSubmit');
        const submitText = document.getElementById('submitText');

        submitBtn.disabled = true;
        submitText.textContent = 'Saving...';

        try {
            const payload = {
                machineId: this.state.editingId || 0,
                machineName: document.getElementById('inputName').value.trim(),
                typeId: parseInt(document.getElementById('inputType').value),
                brandId: parseInt(document.getElementById('inputBrand').value),
                machineModel: document.getElementById('inputModel').value.trim() || null,
                machineTagno: document.getElementById('inputTag').value.trim() || null
            };

            debug('Payload: ' + JSON.stringify(payload));

            const url = this.state.editingId ? `/api/machines/${this.state.editingId}` : '/api/machines';
            const method = this.state.editingId ? 'PUT' : 'POST';

            const response = await fetch(url, {
                method,
                headers: {
                    'Content-Type': 'application/json',
                    'Accept': 'application/json'
                },
                body: JSON.stringify(payload)
            });

            debug('Save response: ' + response.status);

            if (!response.ok) {
                const error = await response.json().catch(() => ({ message: 'Save failed' }));
                throw new Error(error.message || 'Failed to save');
            }

            this.closeModal();
            await this.loadMachines();
            this.showToast(this.state.editingId ? 'Machine updated' : 'Machine created', 'success');

        } catch (error) {
            debug('Save error: ' + error.message);
            this.showToast(error.message, 'error');
        } finally {
            submitBtn.disabled = false;
            submitText.textContent = this.state.editingId ? 'Update' : 'Save Machine';
        }
    }

    promptDelete(id) {
        const machine = this.state.machines.find(m => (m.machineId ?? m.MachineId) === id);
        if (!machine) return;

        this.state.deletingMachine = machine;
        document.getElementById('deleteName').textContent = machine.machineName || machine.MachineName;

        document.getElementById('modalOverlay').classList.remove('hidden');
        document.getElementById('deleteModal').classList.remove('hidden');
    }

    closeDeleteModal() {
        this.closeModal();
    }

    async confirmDelete() {
        if (!this.state.deletingMachine) return;

        const btn = document.getElementById('btnDelete');
        const text = document.getElementById('deleteText');

        btn.disabled = true;
        text.textContent = 'Deleting...';

        try {
            const id = this.state.deletingMachine.machineId || this.state.deletingMachine.MachineId;
            const response = await fetch(`/api/machines/${id}`, { method: 'DELETE' });

            if (!response.ok && response.status !== 204) {
                throw new Error('Delete failed');
            }

            this.closeDeleteModal();
            await this.loadMachines();
            this.showToast('Machine deleted', 'success');

        } catch (error) {
            this.showToast(error.message, 'error');
        } finally {
            btn.disabled = false;
            text.textContent = 'Delete';
        }
    }

    async showCard(id) {
        const machine = this.state.machines.find(m => (m.machineId ?? m.MachineId) === id);
        if (!machine) return;

        const machineId = machine.machineId || machine.MachineId;
        const barcodeText = String(machineId).padStart(12, '0');
        const brand = machine.brandName || machine.BrandName || 'Unknown';

        const brandLogoHtml = this.getBrandLogoHtml(brand, 'large');

        const res = await fetch(`/api/machines/${machineId}/card`);
        const data = await res.json();
        const barcodeUrl = `data:image/png;base64,${data.Barcode}`;

        document.getElementById('cardContent').innerHTML = `
            <div class="mb-4 flex flex-col items-center">
                ${brandLogoHtml}
                <h2 class="text-xl font-bold text-slate-900 mb-1 mt-3">${this.escapeHtml(machine.machineName || machine.MachineName)}</h2>
                <p class="text-sm text-slate-500 font-mono">ID: ${machineId}</p>
            </div>

            <div class="space-y-2 text-left text-sm text-slate-600 mb-4 bg-slate-50 rounded-lg p-3">
                <div class="flex justify-between">
                    <span class="text-slate-400">Name:</span>
                    <span class="font-medium">${this.escapeHtml(machine.machineTypeName || machine.TypeName || 'N/A')}</span>
                </div>
                <div class="flex justify-between">
                    <span class="text-slate-400">Tag:</span>
                    <span class="font-medium">${this.escapeHtml(machine.machineTagno || machine.MachineTagno || 'N/A')}</span>
                </div>
                <div class="flex justify-between">
                    <span class="text-slate-400">Brand:</span>
                    <span class="font-medium text-blue-600">${this.escapeHtml(brand)}</span>
                </div>
            </div>

            <div class="pt-4 border-t border-slate-200">
                <img src="${barcodeUrl}" alt="Barcode" class="mx-auto w-48 h-16 mb-2">
                <p class="text-xs font-mono text-slate-400">${barcodeText}</p>
            </div>
        `;

        document.getElementById('modalOverlay').classList.remove('hidden');
        document.getElementById('cardModal').classList.remove('hidden');
    }

    closeCardModal() {
        this.closeModal();
    }

    async printCard() {
        const card = document.getElementById('cardContent');
        if (!card) return;

        try {
            const canvas = await html2canvas(card, { scale: 3, backgroundColor: '#ffffff' });
            const imgData = canvas.toDataURL('image/png');

            const printWindow = window.open('', '_blank');
            printWindow.document.write(`
                <html>
                    <head>
                        <title>Machine Card</title>
                    </head>
                    <body style="margin:0;display:flex;justify-content:center;align-items:center;min-height:100vh;background:#f8fafc;">
                        <img src="${imgData}" style="max-width:90%;box-shadow:0 10px 40px rgba(0,0,0,0.1);border-radius:12px;">
                    </body>
                </html>
            `);
            printWindow.document.close();
            printWindow.focus();
            printWindow.print();
        } catch (err) {
            console.error(err);
            this.showToast('Print failed', 'error');
        }
    }

    async downloadCard() {
        const card = document.getElementById('cardContent');
        try {
            const canvas = await html2canvas(card, { scale: 2, backgroundColor: '#ffffff' });
            const link = document.createElement('a');
            const name = (card.querySelector('h2')?.textContent || 'machine').replace(/\s+/g, '-');
            link.download = `machine-card-${name}.png`;
            link.href = canvas.toDataURL('image/png');
            link.click();
        } catch (err) {
            this.showToast('Download failed', 'error');
        }
    }

    showLoading(show) {
        document.getElementById('loadingState').classList.toggle('hidden', !show);
    }

    showError(message) {
        document.getElementById('errorState').classList.remove('hidden');
        document.getElementById('errorText').textContent = message;
        document.getElementById('gridView').classList.add('hidden');
        document.getElementById('listView').classList.add('hidden');
        document.getElementById('pagination').classList.add('hidden');
        document.getElementById('emptyState').classList.add('hidden');
    }

    hideError() {
        document.getElementById('errorState').classList.add('hidden');
    }

    showToast(message, type = 'success') {
        const container = document.getElementById('toastContainer');
        const toast = document.createElement('div');

        const colors = type === 'success'
            ? 'bg-emerald-600 text-white'
            : 'bg-red-600 text-white';

        const icon = type === 'success' ? 'fa-check-circle' : 'fa-exclamation-circle';

        toast.className = `${colors} px-4 py-3 rounded-lg shadow-lg flex items-center gap-3 min-w-[300px] transform transition-all duration-300 translate-y-10 opacity-0`;
        toast.innerHTML = `
            <i class="fas ${icon}"></i>
            <span class="font-medium">${message}</span>
        `;

        container.appendChild(toast);

        requestAnimationFrame(() => {
            toast.classList.remove('translate-y-10', 'opacity-0');
        });

        setTimeout(() => {
            toast.classList.add('translate-y-10', 'opacity-0');
            setTimeout(() => toast.remove(), 300);
        }, 3000);
    }

    escapeHtml(text) {
        if (!text) return '';
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }
}

// Initialize when DOM is ready
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        debug('DOM Content Loaded');
        window.machineApp = new MachineInventoryApp();
        window.machineApp.init();
    });
} else {
    debug('DOM already loaded');
    window.machineApp = new MachineInventoryApp();
    window.machineApp.init();
}