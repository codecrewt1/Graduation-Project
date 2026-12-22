document.addEventListener('submit', function (e) {
    const form = e.target;
    if (form.matches && form.matches('form[data-confirm]') && !form.dataset.confirmed) {
        e.preventDefault();
        e.stopPropagation();

        const modalEl = document.getElementById('wpConfirmModal');
        if (!modalEl || typeof bootstrap === 'undefined') return;

        document.getElementById('wpConfirmText').textContent =
            form.getAttribute('data-confirm') || 'Are you sure?';

        const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
        document.getElementById('wpConfirmOk').onclick = function () {
            form.dataset.confirmed = '1';
            form.submit();
        };
        modal.show();
    }
}, true);

document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('.wp-toast').forEach(function (el) {
        bootstrap.Toast.getOrCreateInstance(el, { delay: 6000 }).show();
    });
});

document.addEventListener('DOMContentLoaded', function () {
    const confidentialWrap = document.getElementById('confidentialWrap');
    if (!confidentialWrap) return;

    function toggleConfidential() {
        const checked = document.querySelector('input[name="Category"]:checked');
        const isHr = checked && (checked.value === '2' || checked.value === 'HrComplaint');
        confidentialWrap.classList.toggle('d-none', !isHr);
        if (!isHr) {
            const cb = document.getElementById('IsConfidential');
            if (cb) cb.checked = false;
        }
    }

    document.querySelectorAll('input[name="Category"]').forEach(function (input) {
        input.addEventListener('change', toggleConfidential);
    });
    toggleConfidential();
});

document.addEventListener('DOMContentLoaded', function () {
    const editModal = document.getElementById('editAttendanceModal');
    if (!editModal) return;

    function toLocalInputValue(iso) {
        if (!iso) return '';
        const d = new Date(iso);
        const pad = function (n) { return String(n).padStart(2, '0'); };
        return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()) +
            'T' + pad(d.getHours()) + ':' + pad(d.getMinutes());
    }

    editModal.addEventListener('show.bs.modal', function (event) {
        const btn = event.relatedTarget;
        if (!btn) return;

        const form = editModal.querySelector('form');
        form.querySelector('[name="RecordId"]').value = btn.dataset.id || '';
        form.querySelector('[name="CheckInTime"]').value = toLocalInputValue(btn.dataset.checkin);
        form.querySelector('[name="CheckOutTime"]').value = toLocalInputValue(btn.dataset.checkout);
        form.querySelector('[name="Status"]').value = btn.dataset.status || '1';
        form.querySelector('[name="Note"]').value = '';
    });
});
