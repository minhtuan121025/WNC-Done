/* =====================================================
   PhoneShop — site.js
   Global utilities: keyboard shortcuts, AJAX helpers,
   confirm modal, column config, etc.
===================================================== */

$(function () {

    /* ── Keyboard shortcuts (CRUD) ─────────────────── */
    $(document).on('keydown', function (e) {
        var alt = e.altKey, shift = e.shiftKey;
        if (alt && !shift && e.key === 'n') { // Alt+N → Thêm mới
            var addBtn = $('#btn-add-new');
            if (addBtn.length) { e.preventDefault(); addBtn[0].click(); }
        }
        if (alt && shift && e.key === 'C') { // Alt+Shift+C → Sao chép
            e.preventDefault(); multiCopy();
        }
        if (alt && shift && e.key === 'D') { // Alt+Shift+D → Xóa chọn
            e.preventDefault(); multiDelete();
        }
        if (alt && e.key === 'i') { // Alt+I → Import
            e.preventDefault();
            $('#btn-import').trigger('click');
        }
        if (alt && e.key === 'x') { // Alt+X → Export Excel
            e.preventDefault();
            var exportUrl = $('#export-excel-url').val();
            if (exportUrl) window.location.href = exportUrl;
        }
        if (alt && e.key === 's') { // Alt+S → Submit form
            e.preventDefault();
            $('form').first().submit();
        }
    });

    /* ── Select All checkbox ──────────────────────── */
    $(document).on('change', '#chk-all', function () {
        $('.chk-row').prop('checked', $(this).is(':checked'));
        updateSelectedHighlight();
    });
    $(document).on('change', '.chk-row', function () {
        var total = $('.chk-row').length;
        var checked = $('.chk-row:checked').length;
        $('#chk-all').prop('checked', total === checked)
                     .prop('indeterminate', checked > 0 && checked < total);
        updateSelectedHighlight();
    });

    function updateSelectedHighlight() {
        $('.chk-row').each(function () {
            $(this).closest('tr').toggleClass('selected', $(this).is(':checked'));
        });
        var n = $('.chk-row:checked').length;
        $('#selected-count').text(n > 0 ? n + ' đã chọn' : '');
    }

    function getSelectedIds() {
        return $('.chk-row:checked').map(function () {
            return parseInt($(this).val());
        }).get();
    }

    /* ── Page size change ─────────────────────────── */
    $(document).on('change', '#page-size-select', function () {
        var url = new URL(window.location.href);
        url.searchParams.set('pageSize', $(this).val());
        url.searchParams.set('page', 1);
        window.location.href = url.toString();
    });

    /* ── Column config toggle ─────────────────────── */
    $(document).on('click', '#btn-col-config', function (e) {
        e.stopPropagation();
        $('#col-config-panel').toggleClass('show');
    });
    $(document).on('click', function (e) {
        if (!$(e.target).closest('#col-config-wrapper').length)
            $('#col-config-panel').removeClass('show');
    });
    $(document).on('change', '.col-toggle', function () {
        var col = $(this).data('col');
        var show = $(this).is(':checked');
        $('[data-col-id="' + col + '"]').toggle(show);
        localStorage.setItem('col_' + col, show ? '1' : '0');
    });
    // Restore column visibility
    $('.col-toggle').each(function () {
        var col = $(this).data('col');
        var saved = localStorage.getItem('col_' + col);
        if (saved === '0') {
            $(this).prop('checked', false);
            $('[data-col-id="' + col + '"]').hide();
        }
    });

    /* ── Delete one ───────────────────────────────── */
    window.confirmDelete = function (id, name) {
        $('#del-name').text(name);
        $('#modal-delete').addClass('show');
        $('#btn-confirm-delete').off('click').on('click', function () {
            $.post('/Product/Delete', { id: id }, function (res) {
                if (res.success) { showToast(res.message, 'success'); setTimeout(function(){ location.reload(); }, 900); }
                else showToast(res.message, 'error');
                closeModal('modal-delete');
            });
        });
    };

    /* ── Multi delete ─────────────────────────────── */
    window.multiDelete = function () {
        var ids = getSelectedIds();
        if (!ids.length) { showToast('Vui lòng chọn ít nhất một bản ghi!', 'error'); return; }
        $('#del-name').text(ids.length + ' sản phẩm đã chọn');
        $('#modal-delete').addClass('show');
        $('#btn-confirm-delete').off('click').on('click', function () {
            $.ajax({ url: '/Product/DeleteMultiple', method: 'POST',
                contentType: 'application/json',
                data: JSON.stringify(ids),
                success: function (res) {
                    if (res.success) { showToast(res.message, 'success'); setTimeout(function(){ location.reload(); }, 900); }
                    else showToast(res.message, 'error');
                    closeModal('modal-delete');
                }
            });
        });
    };

    /* ── Copy one ─────────────────────────────────── */
    window.copyRecord = function (id) {
        $.post('/Product/Copy', { id: id }, function (res) {
            if (res.success) { showToast(res.message, 'success'); setTimeout(function(){ location.reload(); }, 900); }
            else showToast(res.message, 'error');
        });
    };

    /* ── Multi copy ───────────────────────────────── */
    window.multiCopy = function () {
        var ids = getSelectedIds();
        if (!ids.length) { showToast('Vui lòng chọn ít nhất một bản ghi!', 'error'); return; }
        $.ajax({ url: '/Product/CopyMultiple', method: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(ids),
            success: function (res) {
                if (res.success) { showToast(res.message, 'success'); setTimeout(function(){ location.reload(); }, 900); }
                else showToast(res.message, 'error');
            }
        });
    };

    /* ── Modal helpers ────────────────────────────── */
    window.closeModal = function (id) {
        $('#' + id).removeClass('show');
    };
    $(document).on('click', '.modal-backdrop', function (e) {
        if (e.target === this) closeModal($(this).attr('id'));
    });

    /* ── Import Excel ─────────────────────────────── */
    $(document).on('change', '#import-file-input', function () {
        var file = this.files[0];
        if (!file) return;
        var formData = new FormData();
        formData.append('file', file);
        showToast('Đang import...', 'info');
        $.ajax({
            url: '/Product/ImportExcel', method: 'POST',
            data: formData, processData: false, contentType: false,
            success: function (res) {
                if (res.success) { showToast(res.message, 'success'); setTimeout(function(){ location.reload(); }, 1200); }
                else showToast(res.message, 'error');
            }
        });
    });

    /* ── Image preview on upload ──────────────────── */
    $(document).on('change', '#imageFile', function () {
        var file = this.files[0];
        if (file) {
            var reader = new FileReader();
            reader.onload = function (e) {
                $('#img-preview').attr('src', e.target.result).show();
            };
            reader.readAsDataURL(file);
        }
    });

    /* ── Toast utility ────────────────────────────── */
    window.showToast = function (msg, type) {
        type = type || 'success';
        var icon = type === 'success' ? 'fa-circle-check' : (type === 'error' ? 'fa-circle-xmark' : 'fa-circle-info');
        var cls  = type === 'success' ? 'toast-success' : (type === 'error' ? 'toast-error' : 'toast-info');
        var t = $('<div class="toast ' + cls + '"><i class="fa ' + icon + '"></i> ' + msg + '</div>');
        $('body').append(t);
        setTimeout(function () { t.css('opacity', '0'); setTimeout(function () { t.remove(); }, 500); }, 2500);
    };

    /* ── Dropdown toggle ──────────────────────────── */
    $(document).on('click', '.btn-actions-dropdown', function (e) {
        e.stopPropagation();
        var menu = $(this).next('.dropdown-menu');
        $('.dropdown-menu').not(menu).removeClass('show');
        menu.toggleClass('show');
    });
    $(document).on('click', function () {
        $('.dropdown-menu').removeClass('show');
    });

    /* ── Live search ──────────────────────────────── */
    var searchTimer;
    $(document).on('input', '#search-input', function () {
        clearTimeout(searchTimer);
        var val = $(this).val();
        searchTimer = setTimeout(function () {
            var url = new URL(window.location.href);
            url.searchParams.set('search', val);
            url.searchParams.set('page', 1);
            window.location.href = url.toString();
        }, 500);
    });

});
