// Randevu formu: hizmet + tarih seçilince REST API'den uygun hekim ve saatleri çeker (jQuery AJAX)
$(function () {
    const $hizmet = $('#HizmetId'), $tarih = $('#tarih'), $vet = $('#VeterinerId'),
          $bas = $('#Baslangic'), $alan = $('#uygunSaatler');

    function hekimleriFiltrele() {
        const hizmetId = $hizmet.val();
        if (!hizmetId) return;
        // GET /api/veterinerler?hizmetId=..  -> sadece bu hizmeti veren hekimler
        $.getJSON('/api/veterinerler', { hizmetId: hizmetId }, function (liste) {
            const secili = $vet.val();
            $vet.find('option:not(:first)').remove();
            liste.forEach(v => $vet.append(new Option(v.adSoyad + ' (' + v.uzmanliklar.join(', ') + ')', v.id)));
            if (liste.some(v => String(v.id) === secili)) $vet.val(secili);
        });
    }

    function saatleriGetir() {
        const hizmetId = $hizmet.val(), tarih = $tarih.val();
        if (!hizmetId || !tarih) return;
        $alan.html('<span class="spinner-border spinner-border-sm"></span> Yükleniyor...');
        // GET /api/veterinerler/uygun?hizmetId=..&tarih=..
        $.getJSON('/api/veterinerler/uygun', { hizmetId: hizmetId, tarih: tarih })
            .done(function (liste) {
                if (liste.length === 0) { $alan.html('<span class="text-danger">Bu tarihte seçilen hizmet için boş saat yok. Başka bir gün deneyin.</span>'); return; }
                $alan.empty();
                liste.forEach(function (h) {
                    const $satir = $('<div class="mb-2"></div>').append($('<div class="fw-semibold text-dark mb-1"></div>').text(h.adSoyad));
                    h.bosSaatler.forEach(function (s) {
                        $('<button type="button" class="btn btn-sm btn-outline-secondary slot-btn"></button>').text(s)
                            .on('click', function () {
                                $('.slot-btn').removeClass('active'); $(this).addClass('active');
                                $vet.val(h.veterinerId);
                                $bas.val(tarih + 'T' + s).trigger('change');
                            }).appendTo($satir);
                    });
                    $alan.append($satir);
                });
            })
            .fail(function () { $alan.html('<span class="text-danger">Uygun saatler alınamadı.</span>'); });
    }

    $hizmet.on('change', function () { hekimleriFiltrele(); saatleriGetir(); });
    $tarih.on('change', saatleriGetir);
    $bas.on('change', function () { const v = $bas.val(); if (v) $tarih.val(v.substring(0, 10)); });
    if ($hizmet.val()) { hekimleriFiltrele(); saatleriGetir(); }
});
