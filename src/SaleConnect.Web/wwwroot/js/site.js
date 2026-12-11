// ===== SaleConnect – script dùng chung =====
window.SaleConnect = {
    /** Lấy anti-forgery token để gửi kèm request AJAX (chống CSRF). */
    token() {
        const el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    },

    formatShort(value) {
        if (value >= 1e9) return (value / 1e9).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tỷ';
        if (value >= 1e6) return (value / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tr';
        return value.toLocaleString('vi-VN') + ' ₫';
    },

    /** Kéo thả thẻ cơ hội giữa các cột giai đoạn trên bảng Kanban. */
    initKanban(moveUrl, lostUrl) {
        let dragged = null;

        document.querySelectorAll('.deal-card[draggable="true"]').forEach(card => {
            card.addEventListener('dragstart', () => { dragged = card; card.classList.add('dragging'); });
            card.addEventListener('dragend', () => { card.classList.remove('dragging'); dragged = null; });
        });

        document.querySelectorAll('.kanban-col').forEach(col => {
            col.addEventListener('dragover', e => { if (dragged) { e.preventDefault(); col.classList.add('drag-over'); } });
            col.addEventListener('dragleave', () => col.classList.remove('drag-over'));
            col.addEventListener('drop', async e => {
                e.preventDefault();
                col.classList.remove('drag-over');
                if (!dragged) return;

                const card = dragged;
                const stage = col.dataset.stage;
                const fromCol = card.closest('.kanban-col');
                if (fromCol === col) return;

                // Thất bại cần nhập lý do → mở hộp thoại
                if (stage === 'Lost') {
                    const form = document.getElementById('lostForm');
                    form.action = lostUrl + '/' + card.dataset.id;
                    bootstrap.Modal.getOrCreateInstance(document.getElementById('lostModal')).show();
                    return;
                }

                const body = new URLSearchParams({ id: card.dataset.id, stage });
                const res = await fetch(moveUrl + '/' + card.dataset.id, {
                    method: 'POST',
                    headers: { 'RequestVerificationToken': SaleConnect.token(), 'X-Requested-With': 'XMLHttpRequest' },
                    body
                });

                if (!res.ok) {
                    const data = await res.json().catch(() => ({}));
                    alert(data.message || 'Không thể chuyển giai đoạn.');
                    return;
                }

                col.querySelector('.kanban-body').prepend(card);
                if (stage === 'Won') { card.classList.add('closed'); card.draggable = false; }
                SaleConnect.refreshKanbanTotals();
            });
        });
    },

    /** Tính lại số thẻ và tổng giá trị mỗi cột sau khi kéo thả. */
    refreshKanbanTotals() {
        document.querySelectorAll('.kanban-col').forEach(col => {
            const cards = col.querySelectorAll('.deal-card');
            const total = [...cards].reduce((s, c) => s + parseFloat(c.dataset.value || 0), 0);
            col.querySelector('.badge').textContent = cards.length;
            col.querySelector('.col-total').textContent = SaleConnect.formatShort(total);
        });
    }
};
