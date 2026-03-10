// HotelSafe Pro - site.js

// Notification bell polling
$(function () {
    if ($('#notificationBell').length) {
        loadNotifications();
        setInterval(loadNotifications, 30000);
    }
});

function loadNotifications() {
    $.get('/Notification/GetUnreadCount', function (data) {
        var badge = $('#notifCount');
        if (data.count > 0) {
            badge.text(data.count > 9 ? '9+' : data.count).removeClass('d-none');
            $('#notificationBell i').addClass('bell-shake');
            setTimeout(function () { $('#notificationBell i').removeClass('bell-shake'); }, 500);
        } else {
            badge.addClass('d-none');
        }
    });

    $.get('/Notification/GetRecent', function (data) {
        var list = $('#notifList');
        if (data.length === 0) {
            list.html('<div class="p-3 text-center text-muted">No new notifications</div>');
            return;
        }
        var html = '';
        data.forEach(function (n) {
            html += '<a href="#" class="dropdown-item py-2 border-bottom" onclick="markRead(' + n.notificationID + ')">' +
                '<div class="small fw-semibold">' + n.message.substring(0, 80) + '</div>' +
                '<div class="small text-muted">' + n.timeAgo + '</div></a>';
        });
        list.html(html);
    });
}

function markRead(id) {
    $.post('/Notification/MarkAsRead', { id: id }, function () { loadNotifications(); });
}

function markAllRead() {
    $.post('/Notification/MarkAllAsRead', function () { loadNotifications(); });
}
