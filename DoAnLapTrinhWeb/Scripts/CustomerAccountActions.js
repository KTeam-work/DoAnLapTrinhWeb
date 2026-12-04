document.addEventListener('click', async function (event) {
    const button = event.target.closest('button[data-customer-lock-url], button[data-customer-invite-url]');
    if (!button || button.disabled) return;

    const locked = button.dataset.lockCustomer === 'true';
    const inviting = Boolean(button.dataset.customerInviteUrl);
    button.disabled = true;
    try {
        const confirmation = inviting ? 'Gửi thông tin đăng nhập và liên kết đặt mật khẩu cho khách hàng?'
            : locked ? 'Khóa tài khoản này và gửi email thông báo cho khách hàng?'
            : 'Mở khóa tài khoản và gửi email thông báo cho khách hàng?';
        const confirmed = await AppDialog.confirm(confirmation);
        if (!confirmed) return;

        const token = document.querySelector('#customerActionToken input[name="__RequestVerificationToken"]').value;
        const data = new URLSearchParams({customerId: button.dataset.customerId, __RequestVerificationToken: token});
        if (!inviting) data.set('locked', String(locked));
        const response = await fetch(button.dataset.customerInviteUrl || button.dataset.customerLockUrl, {
            method: 'POST',
            body: data
        });
        if (!response.ok) throw new Error('Could not set account status');

        const result = await response.json();
        await AppDialog.show(result.message, !result.success ? 'error' : result.emailSent === false ? 'info' : 'success');
        if (result.success) window.location.reload();
    } catch (error) {
        await AppDialog.show(inviting
            ? 'Không thể gửi thông tin đăng nhập. Vui lòng thử lại.'
            : 'Không thể cập nhật trạng thái tài khoản. Vui lòng thử lại.');
    } finally {
        button.disabled = false;
    }
});
