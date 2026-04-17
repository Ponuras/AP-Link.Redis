/* chat.js — SignalR + jQuery + REST API */
$(function () {

    /* ── konfiguracja ───────────────────────────────────────────── */
    const api     = APP.apiBaseUrl;
    const roomId  = APP.roomId;
    const userId  = APP.userId;
    const username = APP.username;

    let typingTimer = null;         // debounce "pisze..."
    let typingUsers = {};           // { userId: username }
    let heartbeatInterval = null;

    /* ── SignalR connection ─────────────────────────────────────── */
    const connection = new signalR.HubConnectionBuilder()
        .withUrl(APP.hubUrl)
        .withAutomaticReconnect([0, 2000, 5000, 10000])
        .build();

    /* ── SignalR: zdarzenia przychodzące ────────────────────────── */

    connection.on('ReceiveMessage', function (msg) {
        appendMessage(msg);
        scrollBottom();
    });

    connection.on('UserTyping', function (indicator) {
        if (indicator.userId === userId) return;
        typingUsers[indicator.userId] = indicator.username;
        renderTyping();
        // usuń po 5s (tyle samo co TTL w Redis)
        setTimeout(function () {
            delete typingUsers[indicator.userId];
            renderTyping();
        }, 5000);
    });

    connection.on('UserStatusChanged', function (status) {
        if (status.isOnline) {
            addUserToList(status.userId, status.username);
        } else {
            removeUserFromList(status.userId);
        }
        updateOnlineCount();
    });

    connection.on('UserJoined', function (uid, uname) {
        appendSystem(uname + ' dołączył do pokoju');
        addUserToList(uid, uname);
        updateOnlineCount();
    });

    connection.on('UserLeft', function (uid) {
        appendSystem('Użytkownik opuścił pokój');
        removeUserFromList(uid);
        updateOnlineCount();
    });

    connection.onreconnecting(function () {
        setConnectionBadge('reconnecting', 'Ponowne łączenie…', 'warning');
    });

    connection.onreconnected(function () {
        setConnectionBadge('connected', 'Online', 'success');
    });

    connection.onclose(function () {
        setConnectionBadge('disconnected', 'Rozłączono', 'danger');
        $('#send-btn').prop('disabled', true);
        clearInterval(heartbeatInterval);
    });

    /* ── start ──────────────────────────────────────────────────── */

    async function start() {
        try {
            await connection.start();
            await connection.invoke('JoinRoom', roomId, userId, username);

            setConnectionBadge('connected', 'Online', 'success');
            $('#send-btn').prop('disabled', false);

            await loadHistory();
            await loadOnlineUsers();

            // heartbeat co 15s — odnawia TTL klucza online w Redis
            heartbeatInterval = setInterval(sendHeartbeat, 15000);
        } catch (err) {
            setConnectionBadge('error', 'Błąd połączenia', 'danger');
            console.error('SignalR start error:', err);
            setTimeout(start, 5000);
        }
    }

    start();

    /* ── wysyłanie wiadomości ───────────────────────────────────── */

    $('#send-btn').on('click', sendMessage);

    $('#msg-input').on('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });

    // wskaźnik "pisze..." — debounce 2.5s
    $('#msg-input').on('input', function () {
        clearTimeout(typingTimer);
        if ($(this).val().length > 0) {
            connection.invoke('StartTyping', roomId, userId, username).catch(() => {});
            typingTimer = setTimeout(function () {}, 2500);
        }
    });

    async function sendMessage() {
        const content = $('#msg-input').val().trim();
        if (!content) return;

        $('#msg-input').val('');
        try {
            await connection.invoke('SendMessage', roomId, userId, username, content);
        } catch (err) {
            console.error('Błąd wysyłania:', err);
            appendSystem('Błąd wysyłania wiadomości.');
        }
    }

    /* ── REST: historia (Redis Streams XRANGE) ──────────────────── */

    async function loadHistory() {
        try {
            const messages = await $.ajax({
                url: api + '/api/rooms/' + roomId + '/chat/messages?count=50',
                method: 'GET'
            });
            $('#messages-container').empty();
            if (messages.length === 0) {
                appendSystem('Brak wiadomości. Napisz pierwszy!');
            } else {
                messages.forEach(appendMessage);
                scrollBottom();
            }
        } catch (err) {
            appendSystem('Nie można załadować historii.');
        }
    }

    /* ── REST: lista online (Redis SCAN chat:online:*) ──────────── */

    async function loadOnlineUsers() {
        try {
            const users = await $.ajax({
                url: api + '/api/users/online',
                method: 'GET'
            });
            $('#online-list').empty();
            if (users.length === 0) {
                $('#online-list').append('<li class="list-group-item text-muted small">Brak użytkowników</li>');
            } else {
                users.forEach(function (u) { addUserToList(u.userId, u.username); });
            }
            updateOnlineCount();
        } catch (err) {
            console.error('Błąd ładowania listy online:', err);
        }
    }

    /* ── REST: heartbeat (Redis EXPIRE — odnawia TTL 30s) ───────── */

    function sendHeartbeat() {
        $.ajax({
            url: api + '/api/users/' + userId + '/heartbeat',
            method: 'POST'
        }).catch(function () {});
    }

    /* ── DOM helpers ────────────────────────────────────────────── */

    function appendMessage(msg) {
        const isOwn    = msg.userId === userId;
        const side     = isOwn ? 'own' : 'other';
        const time     = formatTime(msg.timestamp);
        const nameHtml = isOwn
            ? ''
            : '<div class="small text-muted mb-1 ms-1">' + escHtml(msg.username) + '</div>';

        const html =
            '<div class="message-card d-flex flex-column ' + side + ' mb-2">' +
                nameHtml +
                '<div class="message-bubble">' + escHtml(msg.content) + '</div>' +
                '<div class="small text-muted mt-1 ' + (isOwn ? 'text-end me-1' : 'ms-1') + '">' + time + '</div>' +
            '</div>';

        $('#messages-container').append(html);
    }

    function appendSystem(text) {
        const html =
            '<div class="message-card system mb-2">' +
                '<div class="message-bubble">' + escHtml(text) + '</div>' +
            '</div>';
        $('#messages-container').append(html);
    }

    function renderTyping() {
        const names = Object.values(typingUsers);
        if (names.length === 0) {
            $('#typing-indicator').text('');
            return;
        }
        const label = names.length === 1
            ? names[0] + ' pisze…'
            : names.slice(0, 3).join(', ') + ' piszą…';
        $('#typing-indicator').html(
            '<i class="bi bi-three-dots me-1"></i>' + escHtml(label)
        );
    }

    function addUserToList(uid, uname) {
        if ($('#user-' + uid).length) return;
        const html =
            '<li id="user-' + escAttr(uid) + '" class="list-group-item d-flex align-items-center py-2">' +
                '<span class="user-badge"></span>' + escHtml(uname) +
                (uid === userId ? ' <span class="badge bg-secondary ms-auto">Ty</span>' : '') +
            '</li>';
        $('#online-list').append(html);
    }

    function removeUserFromList(uid) {
        $('#user-' + uid).remove();
        if ($('#online-list li').length === 0) {
            $('#online-list').append('<li class="list-group-item text-muted small">Brak użytkowników</li>');
        }
    }

    function updateOnlineCount() {
        $('#online-count').text($('#online-list li[id]').length);
    }

    function setConnectionBadge(state, label, color) {
        $('#conn-badge')
            .text(label)
            .removeClass('bg-secondary bg-success bg-warning bg-danger')
            .addClass('bg-' + color);
    }

    function scrollBottom() {
        var el = document.getElementById('messages-container');
        el.scrollTop = el.scrollHeight;
    }

    function formatTime(ts) {
        const d = new Date(ts);
        return d.getHours().toString().padStart(2, '0') + ':' +
               d.getMinutes().toString().padStart(2, '0');
    }

    function escHtml(str) {
        return $('<div>').text(String(str)).html();
    }

    function escAttr(str) {
        return String(str).replace(/[^a-z0-9_-]/gi, '_');
    }

    /* ── cleanup przy wyjściu ───────────────────────────────────── */

    window.addEventListener('beforeunload', function () {
        clearInterval(heartbeatInterval);
        $.ajax({ url: api + '/api/users/' + userId, method: 'DELETE', async: false });
        connection.invoke('LeaveRoom', roomId, userId).catch(() => {});
    });
});
