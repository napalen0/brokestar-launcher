// Official server rules. Keep account, conduct and appeal terms in sync with redsuns.ru/terms/.
(() => {
  "use strict";
  // Title, close, support, then pairs of heading and text.
  const messages = {
    "en-US": [
      "Server rules", "Close", "Support",
      "Account", "You must be 14 or older. Under 18, you need a parent’s or guardian’s permission to play and make purchases. Never share your password or transfer your RedSuns ID.",
      "Drifting", "Leave room for tandems. Don’t ram other drivers or block the line. After a spin, wait for a gap before rejoining.",
      "Fair play", "No cheats, artificial score or reward farming, or evading bans. Don’t trade accounts, items or currency for real money outside the service.",
      "Text and voice chat", "Don’t harass, threaten, spam or impersonate staff or other players.",
      "Moderation", "Breaking the rules can lead to a mute or a ban. To appeal, send support your nickname, server and the time of the incident."
    ],
    "ru-RU": [
      "Правила сервера", "Закрыть", "Поддержка",
      "Аккаунт", "Играть можно с 14 лет. До 18 лет для игры и покупок нужно согласие родителей или законного представителя. Никому не сообщай пароль и не передавай свой RedSuns ID.",
      "Дрифт", "Оставляй место для парных заездов. Не тарань других и не перекрывай траекторию. После разворота пропусти поток и только потом возвращайся на трассу.",
      "Честная игра", "Запрещены читы, накрутка очков или наград и обход блокировок. Не торгуй аккаунтами, предметами и валютой за реальные деньги вне сервиса.",
      "Текстовый и голосовой чат", "Не оскорбляй игроков, не угрожай и не спамь. Не выдавай себя за сотрудника или другого игрока.",
      "Модерация", "За нарушения могут ограничить общение или доступ к игре. Для обжалования укажи в обращении ник, сервер и время события."
    ],
    "de-DE": [
      "Serverregeln", "Schließen", "Support",
      "Konto", "Mindestalter: 14 Jahre. Unter 18 brauchst du zum Spielen und für Käufe die Zustimmung deiner Erziehungsberechtigten. Gib weder dein Passwort noch deine RedSuns ID weiter.",
      "Driften", "Lass Platz für Tandems. Ramme niemanden und blockiere nicht die Ideallinie. Warte nach einem Dreher auf eine Lücke.",
      "Fairplay", "Keine Cheats, keine manipulierten Punkte oder Belohnungen, keine Umgehung von Sperren. Handel mit Konten, Gegenständen oder Währung gegen Echtgeld außerhalb des Dienstes ist verboten.",
      "Text- und Sprachchat", "Keine Beleidigungen, Drohungen oder Spam. Gib dich nicht als Teammitglied oder anderer Spieler aus.",
      "Moderation", "Verstöße können zu einer Chat- oder Spielsperre führen. Gib bei einem Einspruch beim Support deinen Namen, den Server und die Uhrzeit des Vorfalls an."
    ],
    "fr-FR": [
      "Règles du serveur", "Fermer", "Assistance",
      "Compte", "Il faut avoir au moins 14 ans. Avant 18 ans, l’accord d’un parent ou représentant légal est nécessaire pour jouer et acheter. Ne partage ni ton mot de passe ni ton RedSuns ID.",
      "Drift", "Laisse de la place aux tandems. Ne percute pas les autres et ne bloque pas la trajectoire. Après un tête-à-queue, attends que la voie soit libre.",
      "Jeu loyal", "Pas de triche, de manipulation des scores ou des récompenses, ni de contournement des sanctions. Aucun échange de comptes, d’objets ou de monnaie contre de l’argent réel hors du service.",
      "Chat écrit et vocal", "Pas d’insultes, de menaces ni de spam. Ne te fais pas passer pour un membre de l’équipe ou un autre joueur.",
      "Modération", "En cas d’infraction, l’accès au chat ou au jeu peut être suspendu. Pour contester, indique à l’assistance ton pseudo, le serveur et l’heure de l’incident."
    ],
    "es-ES": [
      "Normas del servidor", "Cerrar", "Soporte",
      "Cuenta", "Edad mínima: 14 años. Si eres menor de 18, necesitas permiso de tus padres o tutores para jugar y comprar. No compartas tu contraseña ni cedas tu RedSuns ID.",
      "Derrapes", "Deja espacio a los tándems. No embistas a otros pilotos ni bloquees la trazada. Tras un trompo, espera a que haya hueco para volver.",
      "Juego limpio", "No uses trampas, manipules puntos o recompensas ni eludas sanciones. No compres ni vendas cuentas, objetos o monedas por dinero real fuera del servicio.",
      "Chat de texto y voz", "No insultes, amenaces ni envíes spam. No suplantes al personal ni a otros jugadores.",
      "Moderación", "Las infracciones pueden conllevar restricciones de chat o acceso al juego. Para recurrir, indica a soporte tu apodo, servidor y hora del incidente."
    ],
    "es-MX": [
      "Reglas del servidor", "Cerrar", "Soporte",
      "Cuenta", "Debes tener al menos 14 años. Si eres menor de 18, necesitas permiso de tus padres o tutores para jugar y comprar. No compartas tu contraseña ni transfieras tu RedSuns ID.",
      "Drift", "Deja espacio a quienes derrapan en pareja. No choques a propósito ni bloquees la pista. Si pierdes el control, espera a que haya espacio para regresar.",
      "Juego limpio", "No hagas trampa, manipules puntos o recompensas ni evadas sanciones. No compres ni vendas cuentas, artículos o monedas por dinero real fuera del servicio.",
      "Chat de texto y voz", "No insultes, amenaces ni envíes spam. No te hagas pasar por el personal ni por otro jugador.",
      "Moderación", "Las infracciones pueden limitar tu acceso al chat o al juego. Para apelar, envía a soporte tu apodo, el servidor y la hora del incidente."
    ],
    "pt-BR": [
      "Regras do servidor", "Fechar", "Suporte",
      "Conta", "Você precisa ter pelo menos 14 anos. Menores de 18 precisam de autorização dos pais ou responsáveis para jogar e fazer compras. Não compartilhe sua senha nem transfira seu RedSuns ID.",
      "Drift", "Dê espaço para as duplas. Não bata nos outros pilotos de propósito nem bloqueie a trajetória. Se rodar, espere a pista ficar livre para voltar.",
      "Jogo limpo", "Não use trapaças, manipule pontos ou recompensas nem burle punições. Não negocie contas, itens ou moedas por dinheiro real fora do serviço.",
      "Chat de texto e voz", "Sem ofensas, ameaças ou spam. Não se passe por um membro da equipe ou outro jogador.",
      "Moderação", "Infrações podem restringir seu acesso ao chat ou ao jogo. Para recorrer, envie ao suporte seu apelido, o servidor e o horário do incidente."
    ],
    "pt-PT": [
      "Regras do servidor", "Fechar", "Apoio",
      "Conta", "Tens de ter pelo menos 14 anos. Se fores menor de 18, precisas da autorização dos teus pais ou responsáveis legais para jogar e fazer compras. Não partilhes a tua palavra-passe nem cedas o teu RedSuns ID.",
      "Drift", "Dá espaço aos pares. Não abalroes os outros pilotos nem bloqueies a trajetória. Se fizeres um pião, espera que a pista fique livre antes de voltar.",
      "Jogo limpo", "Não uses batotas, manipules pontos ou recompensas nem contornes sanções. Não negoceies contas, itens ou moedas por dinheiro real fora do serviço.",
      "Chat de texto e voz", "Não insultes, ameaces nem envies spam. Não te faças passar por um membro da equipa ou outro jogador.",
      "Moderação", "As infrações podem limitar o acesso ao chat ou ao jogo. Para recorrer, comunica à equipa de apoio a tua alcunha, o servidor e a hora do incidente."
    ],
    "ja-JP": [
      "サーバールール", "閉じる", "サポート",
      "アカウント", "利用は14歳以上の方に限ります。18歳未満の方はプレイや購入に保護者の同意が必要です。パスワードを他人に教えたり、RedSuns IDを譲渡したりしないでください。",
      "ドリフト", "追走中の車に十分なスペースを空けましょう。故意の衝突や進路妨害は禁止です。スピンしたら、後続車が通過してからコースに戻ってください。",
      "フェアプレイ", "チート、スコアや報酬の不正取得、利用制限の回避は禁止です。サービス外でアカウント、アイテム、ゲーム内通貨を現金で売買しないでください。",
      "テキスト・ボイスチャット", "暴言、脅迫、スパム行為、スタッフや他のプレイヤーへのなりすましは禁止です。",
      "違反への対応", "違反するとチャットやゲームの利用が制限されることがあります。異議申し立ての際は、ニックネーム、サーバー、発生日時をサポートにお知らせください。"
    ],
    "it-IT": [
      "Regole del server", "Chiudi", "Assistenza",
      "Account", "L’età minima è 14 anni. Se hai meno di 18 anni, per giocare e fare acquisti serve il consenso di un genitore o tutore. Non condividere la password e non cedere il tuo RedSuns ID.",
      "Drift", "Lascia spazio alle coppie in derapata. Non speronare gli altri e non bloccare la traiettoria. Dopo un testacoda, aspetta un varco prima di rientrare.",
      "Gioco corretto", "Non usare trucchi, non alterare punteggi o premi e non aggirare le sanzioni. Non scambiare account, oggetti o valuta per denaro reale al di fuori del servizio.",
      "Chat di testo e vocale", "Niente insulti, minacce o spam. Non fingerti un membro dello staff o un altro giocatore.",
      "Moderazione", "Le violazioni possono comportare limitazioni della chat o del gioco. Per fare ricorso, comunica all’assistenza il tuo nickname, il server e l’orario dell’accaduto."
    ],
    "ko-KR": [
      "서버 규칙", "닫기", "고객 지원",
      "계정", "만 14세부터 이용할 수 있습니다. 만 18세 미만은 플레이와 구매에 부모님이나 법정 대리인의 동의가 필요합니다. 비밀번호를 공유하거나 RedSuns ID를 양도하지 마세요.",
      "드리프트", "함께 드리프트하는 차량에 공간을 내주세요. 고의로 충돌하거나 주행 경로를 막지 마세요. 차가 회전했다면 뒤따르는 차를 먼저 보낸 후 복귀하세요.",
      "공정한 플레이", "치트 사용, 점수나 보상 조작, 이용 제한 우회는 금지됩니다. 서비스 밖에서 계정, 아이템, 게임 화폐를 현금으로 거래하지 마세요.",
      "문자 및 음성 채팅", "욕설, 협박, 도배를 하지 마세요. 운영진이나 다른 플레이어를 사칭하지 마세요.",
      "제재 및 이의 신청", "규칙을 위반하면 채팅이나 게임 이용이 제한될 수 있습니다. 이의를 신청하려면 닉네임, 서버, 발생 시각을 고객 지원에 알려 주세요."
    ],
    "pl-PL": [
      "Zasady serwera", "Zamknij", "Pomoc",
      "Konto", "Minimalny wiek to 14 lat. Przed ukończeniem 18 lat potrzebujesz zgody rodzica lub opiekuna na grę i zakupy. Nie udostępniaj hasła ani nie przekazuj swojego RedSuns ID.",
      "Drift", "Zostaw miejsce na jazdę w parach. Nie taranuj innych i nie blokuj toru jazdy. Po obrocie zaczekaj na wolne miejsce, zanim wrócisz na trasę.",
      "Uczciwa gra", "Nie oszukuj, nie nabijaj sztucznie punktów ani nagród i nie omijaj blokad. Nie handluj kontami, przedmiotami ani walutą za prawdziwe pieniądze poza serwisem.",
      "Czat tekstowy i głosowy", "Nie obrażaj, nie groź i nie spamuj. Nie podszywaj się pod zespół ani innych graczy.",
      "Moderacja", "Naruszenie zasad może skutkować blokadą czatu lub gry. Aby się odwołać, podaj pomocy technicznej swój pseudonim, serwer i czas zdarzenia."
    ],
    "zh-CN": [
      "服务器规则", "关闭", "客服",
      "账号", "须年满 14 岁。未满 18 岁的玩家在游戏和消费前须征得父母或监护人同意。请勿分享密码或转让 RedSuns ID。",
      "漂移", "为双车漂移留出空间，不得故意撞车或阻挡行车路线。车辆失控打转后，等待其他车辆通过再返回赛道。",
      "公平游戏", "禁止作弊、刷分、刷奖励或绕过封禁。禁止在本服务之外用真钱交易账号、物品或游戏币。",
      "文字和语音聊天", "禁止辱骂、威胁、刷屏或冒充工作人员和其他玩家。",
      "违规处理", "违规可能导致禁言或封号。如需申诉，请向客服提供昵称、服务器和事发时间。"
    ],
    "zh-TW": [
      "伺服器規則", "關閉", "客服",
      "帳號", "須年滿 14 歲。未滿 18 歲的玩家在遊玩和消費前須取得父母或監護人同意。請勿分享密碼或轉讓 RedSuns ID。",
      "甩尾", "為雙車甩尾留出空間，不得故意衝撞其他車手或阻擋行車路線。車輛失控打轉後，等其他車輛通過再返回賽道。",
      "公平遊戲", "禁止作弊、刷分、刷獎勵或規避停權。禁止在本服務之外用現金交易帳號、物品或遊戲幣。",
      "文字與語音聊天", "禁止辱罵、威脅、洗頻或冒充工作人員和其他玩家。",
      "違規處理", "違規可能導致禁言或停權。如需申訴，請向客服提供暱稱、伺服器和事發時間。"
    ],
    "uk-UA": [
      "Правила сервера", "Закрити", "Підтримка",
      "Обліковий запис", "Грати можна з 14 років. До 18 років для гри й покупок потрібна згода батьків або законного представника. Нікому не повідомляй пароль і не передавай свій RedSuns ID.",
      "Дрифт", "Залишай місце для парних заїздів. Не тарань інших і не перекривай траєкторію. Після розвороту пропусти інші авто, перш ніж повернутися на трасу.",
      "Чесна гра", "Заборонено використовувати чити, накручувати бали й нагороди та обходити блокування. Не торгуй акаунтами, предметами й валютою за реальні гроші поза сервісом.",
      "Текстовий і голосовий чат", "Не ображай гравців, не погрожуй і не спам. Не видавай себе за працівника або іншого гравця.",
      "Модерація", "За порушення можуть обмежити спілкування чи доступ до гри. Щоб оскаржити рішення, повідом підтримці нік, сервер і час події."
    ],
    "tr-TR": [
      "Sunucu kuralları", "Kapat", "Destek",
      "Hesap", "En az 14 yaşında olmalısın. 18 yaşından küçüksen oynamak ve alışveriş yapmak için ebeveyninin veya vasinin izni gerekir. Şifreni paylaşma, RedSuns ID’ni devretme.",
      "Drift", "Tandem yapan sürücülere yer bırak. Başkalarına kasıtlı olarak çarpma ve yolu kapatma. Spin atarsan piste dönmeden önce yolun boşalmasını bekle.",
      "Adil oyun", "Hile yapma, haksız puan veya ödül kazanma, yasakları aşmaya çalışma. Hizmet dışında gerçek parayla hesap, eşya veya oyun parası alıp satma.",
      "Yazılı ve sesli sohbet", "Hakaret, tehdit ve spam yasaktır. Kendini yetkili veya başka bir oyuncu olarak tanıtma.",
      "Yaptırımlar", "İhlaller sohbet veya oyun erişiminin kısıtlanmasına yol açabilir. İtiraz etmek için takma adını, sunucuyu ve olay saatini desteğe bildir."
    ],
    "ar-SA": [
      "قواعد الخادم", "إغلاق", "الدعم",
      "الحساب", "يجب ألا يقل عمرك عن 14 عامًا. إذا كنت دون 18 عامًا فتحتاج إلى إذن ولي أمرك للعب والشراء. لا تشارك كلمة مرورك ولا تنقل حساب RedSuns ID إلى غيرك.",
      "الدرفت", "اترك مساحة للانجراف الثنائي. لا تصطدم بالسائقين عمدًا ولا تسد مسارهم. إذا دارت سيارتك، فانتظر خلو المسار قبل العودة.",
      "اللعب النزيه", "يُمنع الغش والتلاعب بالنقاط أو المكافآت وتجاوز الحظر. لا تتاجر بالحسابات أو العناصر أو عملة اللعبة مقابل أموال حقيقية خارج الخدمة.",
      "الدردشة النصية والصوتية", "لا تُهِن الآخرين أو تهددهم أو ترسل رسائل مزعجة. لا تنتحل صفة أحد المشرفين أو اللاعبين.",
      "الإشراف", "قد تؤدي المخالفات إلى تقييد الدردشة أو اللعب. للاعتراض، أرسل اسمك في اللعبة واسم الخادم ووقت الواقعة إلى الدعم."
    ],
    "nl-NL": [
      "Serverregels", "Sluiten", "Ondersteuning",
      "Account", "Je moet minstens 14 zijn. Ben je jonger dan 18? Dan heb je toestemming van een ouder of voogd nodig om te spelen en aankopen te doen. Deel je wachtwoord niet en draag je RedSuns ID niet over.",
      "Driften", "Geef tandems de ruimte. Ram anderen niet en blokkeer de rijlijn niet. Wacht na een spin op een opening voordat je weer invoegt.",
      "Eerlijk spelen", "Geen cheats, kunstmatig verkregen punten of beloningen en geen omzeiling van blokkades. Handel buiten de dienst niet in accounts, voorwerpen of spelvaluta voor echt geld.",
      "Tekst- en spraakchat", "Beledig of bedreig niemand en verstuur geen spam. Doe je niet voor als medewerker of andere speler.",
      "Moderatie", "Bij overtredingen kan je toegang tot de chat of het spel worden beperkt. Vermeld bij bezwaar je spelersnaam, de server en het tijdstip van het incident."
    ],
    "hi-IN": [
      "सर्वर के नियम", "बंद करें", "सहायता",
      "खाता", "उम्र कम से कम 14 साल होनी चाहिए। अगर आपकी उम्र 18 साल से कम है, तो खेलने और खरीदारी के लिए माता-पिता या अभिभावक की अनुमति ज़रूरी है। पासवर्ड साझा न करें और अपनी RedSuns ID किसी को न दें।",
      "ड्रिफ़्ट", "जोड़ी में ड्रिफ़्ट करने वालों को जगह दें। जानबूझकर टक्कर न मारें और रास्ता न रोकें। कार घूम जाए तो रास्ता खाली होने पर ही ट्रैक पर लौटें।",
      "निष्पक्ष खेल", "चीट का इस्तेमाल, गलत तरीके से अंक या इनाम हासिल करना और प्रतिबंध से बचने की कोशिश करना मना है। सेवा के बाहर असली पैसों से खाते, आइटम या गेम की मुद्रा न खरीदें या बेचें।",
      "टेक्स्ट और वॉइस चैट", "गाली, धमकी या स्पैम न भेजें। स्टाफ़ या किसी और खिलाड़ी की पहचान का इस्तेमाल न करें।",
      "कार्रवाई", "नियम तोड़ने पर चैट या गेम का इस्तेमाल सीमित हो सकता है। अपील करने के लिए सहायता टीम को अपना निकनेम, सर्वर और घटना का समय बताएँ।"
    ]
  };

  const contacts = [
    ["Telegram", "https://t.me/redsuns_exe"],
    ["Discord", "https://discord.com/invite/39gawhPvsf"]
  ];
  let panel;
  function buildDialog() {
    const style = document.createElement("style");
    style.textContent = `
      #bs-rulebook {
        --pad:clamp(16px, 3vw, 32px);
        width:min(680px, 94vw); max-width:94vw; max-height:90vh;
        padding:0; border:1px solid var(--line); border-radius:20px;
        color:var(--ink); background:#171719; box-shadow:0 24px 90px #0009;
        font:400 clamp(15px, 1vw, 18px)/1.52 var(--font);
        box-sizing:border-box; margin:auto; overflow:hidden; text-align:start;
      }
      #bs-rulebook[open] { display:flex; flex-direction:column }
      #bs-rulebook::backdrop { background:rgb(0 0 0 / 72%); backdrop-filter:blur(8px) }
      #bs-rulebook header, #bs-rulebook footer { display:flex; align-items:center; gap:12px; padding:16px var(--pad); flex:none }
      #bs-rulebook header { justify-content:space-between; border-bottom:1px solid var(--line) }
      #bs-rulebook h1 { margin:3px 0 0; font-size:1.6em; line-height:1.2 }
      #bs-rulebook small { font-weight:700; font-size:.74em; color:var(--accent); letter-spacing:.09em; text-transform:uppercase }
      #bs-rulebook ol { margin:0; padding:0 var(--pad); overflow:auto; overscroll-behavior:contain; scrollbar-color:#555 transparent; list-style:none; counter-reset:rule }
      #bs-rulebook ol:focus-visible { outline-offset:-3px }
      #bs-rulebook li { display:grid; grid-template-columns:2em 1fr; padding:16px 0; counter-increment:rule }
      #bs-rulebook li+li { border-top:1px solid var(--line) }
      #bs-rulebook li::before { content:counter(rule,decimal-leading-zero); color:var(--accent); font-weight:700; font-size:.85em; padding-top:.22em }
      #bs-rulebook h2 { margin:0; font-size:1.06em }
      #bs-rulebook p { margin:4px 0 0; color:var(--soft); grid-column:2 }
      #bs-rulebook footer { border-top:1px solid var(--line); flex-wrap:wrap; font-size:.92em; gap:6px 15px }
      #bs-rulebook footer span { margin-inline-end:auto; color:var(--soft) }
      #bs-rulebook button { min-height:40px; text-align:center; border-radius:9px; font-weight:650 }
      #bs-rulebook header button { width:40px; flex:none; background:#ffffff12; font-size:1.45em; line-height:1 }
      #bs-rulebook footer button { color:var(--accent) }
      #bs-rulebook button:hover { color:white; background:#ffffff18 }
      @media(max-height:510px) { #bs-rulebook header, #bs-rulebook footer { padding-block:7px } #bs-rulebook h1 { font-size:1.15em } }
    `;
    document.head.append(style);
    const dialog = document.createElement("dialog");
    dialog.id = "bs-rulebook";
    dialog.setAttribute("aria-labelledby", "bs-rulebook-title");
    dialog.innerHTML = `<header><div><small dir="ltr">RedSuns / Brokestar</small><h1 id="bs-rulebook-title"></h1></div>
      <button type="button" autofocus>×</button></header>
      <ol tabindex="0"></ol>
      <footer><span></span></footer>`;
    dialog.querySelector("button").onclick = () => dialog.close();
    for (const [name, url] of contacts) {
      const link = document.createElement("button");
      link.type = "button";
      link.dir = "ltr";
      link.textContent = name + " ↗";
      link.onclick = () => window.openPlayerLink(url);
      dialog.querySelector("footer").append(link);
    }
    dialog.addEventListener("click", event => {
      if (event.target !== dialog) return;
      const box = dialog.getBoundingClientRect();
      if (event.clientX < box.left || event.clientX > box.right ||
          event.clientY < box.top || event.clientY > box.bottom) dialog.close();
    });
    document.body.append(dialog);
    return dialog;
  }

  // The underlying account page also binds Escape to leaving the server.
  window.addEventListener("keydown", event => {
    if (!panel?.open) return;
    event.stopImmediatePropagation();
    if (event.key === "Escape") {
      event.preventDefault();
      panel.close();
    }
  }, true);

  window.showBrokestarRules = function (tag) {
    if (!panel) panel = buildDialog();
    const locale = Object.hasOwn(messages, tag) ? tag : "en-US";
    panel.lang = locale;
    panel.dir = locale === "ar-SA" ? "rtl" : "ltr";
    const [title, close, help, ...rows] = messages[locale];
    panel.querySelector("h1").textContent = title;
    panel.querySelector("button").setAttribute("aria-label", close);
    panel.querySelector("footer span").textContent = help;
    const list = panel.querySelector("ol");
    list.replaceChildren();
    for (let i = 0; i < rows.length; i += 2) {
      const item = document.createElement("li");
      const heading = document.createElement("h2");
      heading.textContent = rows[i];
      const text = document.createElement("p");
      text.textContent = rows[i + 1];
      item.append(heading, text);
      list.append(item);
    }
    if (!panel.open) panel.showModal();
    list.scrollTop = 0;
  };
})();
