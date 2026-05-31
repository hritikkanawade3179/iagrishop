// ── Sidebar Toggle ───────────────────────────────────
$(document).ready(function () {
    $('#sidebarToggle').on('click', function () {
        var sidebar = $('#sidebar');
        var content = $('#content');
        if ($(window).width() <= 768) {
            sidebar.toggleClass('mobile-open');
        } else {
            sidebar.toggleClass('collapsed');
            content.toggleClass('expanded');
            localStorage.setItem('sidebarCollapsed', sidebar.hasClass('collapsed'));
        }
    });

    // Restore sidebar state
    if (localStorage.getItem('sidebarCollapsed') === 'true' && $(window).width() > 768) {
        $('#sidebar').addClass('collapsed');
        $('#content').addClass('expanded');
    }

    // Auto-dismiss alerts
    setTimeout(function () {
        $('.alert').fadeOut('slow');
    }, 4000);

    // Initialize DataTables on .data-table class
    if ($.fn.DataTable) {
        $('.data-table').each(function () {
            if (!$.fn.DataTable.isDataTable(this)) {
                $(this).DataTable({
                    responsive: true,
                    pageLength: 25,
                    order: [[0, 'desc']],
                    dom: 'Bfrtip',
                    buttons: [
                        { extend: 'excel', className: 'btn btn-sm btn-success', text: '<i class="fas fa-file-excel me-1"></i>Excel' },
                        { extend: 'print', className: 'btn btn-sm btn-info', text: '<i class="fas fa-print me-1"></i>Print' },
                        { extend: 'csv', className: 'btn btn-sm btn-secondary', text: '<i class="fas fa-file-csv me-1"></i>CSV' }
                    ],
                    language: {
                        search: 'Search:',
                        lengthMenu: 'Show _MENU_ entries',
                        zeroRecords: 'No records found',
                        info: 'Showing _START_ to _END_ of _TOTAL_ entries',
                        infoEmpty: 'No entries available',
                        paginate: { first: '«', last: '»', next: '›', previous: '‹' }
                    }
                });
            }
        });
    }
});

// ── Number Formatting Helpers ────────────────────────
function formatCurrency(value) {
    return '₹' + parseFloat(value || 0).toFixed(2);
}

function formatNumber(value, decimals = 2) {
    return parseFloat(value || 0).toFixed(decimals);
}

// ── Confirm Dialog ───────────────────────────────────
function confirmDelete(formId, message) {
    if (confirm(message || 'Are you sure you want to delete this record?')) {
        document.getElementById(formId).submit();
    }
}

// ── Toast notification ───────────────────────────────
function showToast(message, type = 'success') {
    var toastEl = document.createElement('div');
    toastEl.className = `alert alert-${type} position-fixed bottom-0 end-0 m-3`;
    toastEl.style.zIndex = '9999';
    toastEl.innerHTML = message;
    document.body.appendChild(toastEl);
    setTimeout(() => toastEl.remove(), 3000);
}
