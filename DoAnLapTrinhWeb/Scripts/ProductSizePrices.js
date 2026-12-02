const ProductSizePrices = {
    format(value) {
        const parts = value.replace(/\./g, '').match(/^(\d+)(,\d*)?$/);
        return parts ? parts[1].replace(/\B(?=(\d{3})+(?!\d))/g, '.') + (parts[2] || '') : value;
    },

    load(groupId, prices) {
        const group = document.getElementById(groupId);
        group.querySelectorAll('[data-size-definition]').forEach(input => {
            const price = prices.find(item => String(item.DefinitionId) === input.dataset.sizeDefinition);
            input.value = price ? this.format(String(price.Price).replace('.', ',')) : '';
            input.setCustomValidity('');
        });
    },

    append(groupId, body) {
        const group = document.getElementById(groupId);
        const inputs = Array.from(group.querySelectorAll('[data-size-definition]'));
        const priced = inputs.filter(input => input.value !== '');
        const invalid = priced.find(input => {
            const value = input.value;
            return !/^(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d{1,2})?$/.test(value) ||
                Number(value.replace(/\./g, '').replace(',', '.')) > 9999999999.99;
        });
        if (invalid) {
            invalid.setCustomValidity('Nhập giá không âm, tối đa hai chữ số thập phân.');
            invalid.reportValidity();
            return -1;
        }

        priced.forEach((input, index) => {
            body.append('sizePrices[' + index + '].DefinitionId', input.dataset.sizeDefinition);
            const price = input.value.replace(/\./g, '').replace(',', group.dataset.decimalSeparator);
            body.append('sizePrices[' + index + '].Price', price);
        });
        return priced.length;
    }
};

document.addEventListener('input', function (event) {
    const input = event.target;
    if (!input.matches('[data-size-definition]')) return;
    input.setCustomValidity('');

    let value = input.value;
    if (event.inputType === 'insertFromPaste') {
        if (/^\d+\.\d{1,2}$/.test(value)) value = value.replace('.', ',');
        else if (value.includes('.') && !/^\d{1,3}(?:\.\d{3})+(?:,\d{1,2})?$/.test(value)) return;
    } else if (event.data === '.' && input.selectionStart === value.length && value.endsWith('.') && !value.includes(',')) {
        value = value.slice(0, -1) + ',';
    }

    const formatted = ProductSizePrices.format(value);
    if (formatted === input.value) return;

    let remaining = value.slice(0, input.selectionStart).replace(/\./g, '').length;
    let caret = 0;
    while (remaining > 0 && caret < formatted.length) {
        if (formatted[caret] !== '.') remaining--;
        caret++;
    }
    input.value = formatted;
    input.setSelectionRange(caret, caret);
});
