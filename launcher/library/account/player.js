// Shared RedSuns ID flows for the launcher and in-game WebView.
(() => {
  "use strict";
  const texts = {
    "en-US": "Choose an account already linked to your RedSuns ID.|Sign in with your linked Discord account in the browser, then enter the 8-digit code here.|New password (8–128 characters)|Repeat new password|Passwords do not match.|Password changed. Sign in again.|Invalid or expired code. Try again.|Open Telegram, start the bot and approve only if the request number matches.|Waiting for confirmation…|Confirm the link, then return here.|Linked|Open again|Start over|Too many attempts. Try again later.|This request has expired.|Linking available from|Support never asks for your password or codes.|Access denied.|Current RedSuns ID password",
    "ru-RU": "Выбери аккаунт, который уже привязан к твоему RedSuns ID.|Войди в привязанный Discord в браузере и введи здесь восьмизначный код со страницы подтверждения.|Новый пароль (8–128 символов)|Повтори новый пароль|Пароли не совпадают.|Пароль изменён. Войди заново.|Код неверный или устарел. Попробуй ещё раз.|Открой Telegram и запусти бота. Подтверди запрос, только если совпадает номер.|Ждём подтверждения…|Подтверди привязку и вернись сюда.|Привязано|Открыть снова|Начать заново|Слишком много попыток. Попробуй позже.|Срок действия запроса истёк.|Привязка доступна с|Поддержка не спрашивает пароли и коды.|Доступ запрещён.|Текущий пароль RedSuns ID",
    "de-DE": "Wähle ein Konto, das schon mit deiner RedSuns ID verknüpft ist.|Melde dich im Browser mit deinem verknüpften Discord-Konto an und gib hier den achtstelligen Code ein.|Neues Passwort (8–128 Zeichen)|Neues Passwort wiederholen|Die Passwörter stimmen nicht überein.|Passwort geändert. Melde dich erneut an.|Code ungültig oder abgelaufen. Versuche es erneut.|Öffne Telegram und starte den Bot. Bestätige nur, wenn die Anfragenummer übereinstimmt.|Warte auf Bestätigung…|Bestätige die Verknüpfung und kehre hierher zurück.|Verknüpft|Erneut öffnen|Neu beginnen|Zu viele Versuche. Versuche es später erneut.|Anfrage abgelaufen.|Verknüpfung möglich ab|Der Support fragt nie nach Passwörtern oder Codes.|Zugriff verweigert.|Aktuelles Passwort deiner RedSuns ID",
    "fr-FR": "Choisis un compte déjà associé à ton RedSuns ID.|Connecte-toi au compte Discord associé dans ton navigateur, puis saisis ici le code à 8 chiffres.|Nouveau mot de passe (8 à 128 caractères)|Confirme le nouveau mot de passe|Les mots de passe ne correspondent pas.|Mot de passe modifié. Reconnecte-toi.|Code invalide ou expiré. Réessaie.|Ouvre Telegram et démarre le bot. Confirme uniquement si le numéro de demande correspond.|En attente de confirmation…|Confirme l’association, puis reviens ici.|Compte associé|Rouvrir|Recommencer|Trop de tentatives. Réessaie plus tard.|Cette demande a expiré.|Association possible à partir du|L’assistance ne demande jamais ton mot de passe ni tes codes.|Accès refusé.|Mot de passe actuel de ton RedSuns ID",
    "es-ES": "Elige una cuenta ya vinculada a tu RedSuns ID.|Inicia sesión en tu cuenta de Discord vinculada desde el navegador y escribe aquí el código de 8 dígitos.|Nueva contraseña (8–128 caracteres)|Repite la nueva contraseña|Las contraseñas no coinciden.|Contraseña actualizada. Vuelve a iniciar sesión.|Código incorrecto o caducado. Inténtalo de nuevo.|Abre Telegram e inicia el bot. Confirma solo si el número de solicitud coincide.|Esperando confirmación…|Confirma la vinculación y vuelve aquí.|Vinculado|Volver a abrir|Empezar de nuevo|Demasiados intentos. Inténtalo más tarde.|La solicitud ha caducado.|Vinculación disponible desde el|Soporte nunca te pedirá contraseñas ni códigos.|Acceso denegado.|Contraseña actual de RedSuns ID",
    "es-MX": "Elige una cuenta vinculada a tu RedSuns ID.|Inicia sesión en tu cuenta vinculada de Discord en el navegador y escribe aquí el código de 8 dígitos.|Nueva contraseña (8–128 caracteres)|Repite la nueva contraseña|Las contraseñas no coinciden.|Se cambió tu contraseña. Vuelve a iniciar sesión.|Código incorrecto o vencido. Vuelve a intentarlo.|Abre Telegram e inicia el bot. Confirma solo si el número de solicitud coincide.|Esperando confirmación…|Confirma el vínculo y regresa aquí.|Vinculado|Abrir de nuevo|Volver a empezar|Demasiados intentos. Inténtalo más tarde.|Esta solicitud venció.|Puedes vincular a partir de|Soporte nunca te pedirá contraseñas ni códigos.|Acceso denegado.|Contraseña actual de RedSuns ID",
    "pt-BR": "Escolha uma conta já vinculada ao seu RedSuns ID.|Entre na conta vinculada do Discord no navegador e digite aqui o código de 8 dígitos.|Nova senha (8–128 caracteres)|Repita a nova senha|As senhas não coincidem.|Senha alterada. Entre novamente.|Código inválido ou expirado. Tente de novo.|Abra o Telegram e inicie o bot. Confirme apenas se o número da solicitação coincidir.|Aguardando confirmação…|Confirme o vínculo e volte aqui.|Vinculado|Abrir novamente|Recomeçar|Muitas tentativas. Tente mais tarde.|A solicitação expirou.|Vínculo disponível a partir de|O suporte nunca pede sua senha ou códigos.|Acesso negado.|Senha atual do RedSuns ID",
    "pt-PT": "Escolhe uma conta já associada ao teu RedSuns ID.|Entra na conta associada do Discord no navegador e introduz aqui o código de 8 dígitos.|Nova palavra-passe (8–128 caracteres)|Repete a nova palavra-passe|As palavras-passe não coincidem.|Palavra-passe alterada. Volta a iniciar sessão.|Código inválido ou expirado. Tenta novamente.|Abre o Telegram e inicia o bot. Confirma apenas se o número do pedido corresponder.|A aguardar confirmação…|Confirma a associação e volta aqui.|Associado|Abrir novamente|Recomeçar|Demasiadas tentativas. Tenta mais tarde.|O pedido expirou.|Associação disponível a partir de|O apoio nunca pede palavras-passe ou códigos.|Acesso negado.|Palavra-passe atual do RedSuns ID",
    "it-IT": "Scegli un account già collegato al tuo RedSuns ID.|Accedi all’account Discord collegato nel browser e inserisci qui il codice a 8 cifre.|Nuova password (8–128 caratteri)|Ripeti la nuova password|Le password non coincidono.|Password cambiata. Accedi di nuovo.|Codice non valido o scaduto. Riprova.|Apri Telegram e avvia il bot. Conferma solo se il numero della richiesta corrisponde.|In attesa di conferma…|Conferma il collegamento e torna qui.|Collegato|Riapri|Ricomincia|Troppi tentativi. Riprova più tardi.|Richiesta scaduta.|Collegamento disponibile dal|L’assistenza non ti chiederà mai password o codici.|Accesso negato.|Password attuale del RedSuns ID",
    "pl-PL": "Wybierz konto powiązane już z twoim RedSuns ID.|Zaloguj się przez przeglądarkę do powiązanego konta Discord i wpisz tu 8-cyfrowy kod.|Nowe hasło (8–128 znaków)|Powtórz nowe hasło|Hasła nie są identyczne.|Hasło zmienione. Zaloguj się ponownie.|Kod jest nieprawidłowy lub wygasł. Spróbuj ponownie.|Otwórz Telegram i uruchom bota. Potwierdź tylko wtedy, gdy numer żądania się zgadza.|Oczekiwanie na potwierdzenie…|Potwierdź powiązanie i wróć tutaj.|Połączono|Otwórz ponownie|Zacznij od nowa|Zbyt wiele prób. Spróbuj później.|Żądanie wygasło.|Powiązanie dostępne od|Pomoc techniczna nigdy nie pyta o hasła ani kody.|Odmowa dostępu.|Obecne hasło RedSuns ID",
    "uk-UA": "Вибери обліковий запис, уже прив’язаний до твого RedSuns ID.|Увійди в прив’язаний Discord у браузері та введи тут восьмизначний код.|Новий пароль (8–128 символів)|Повтори новий пароль|Паролі не збігаються.|Пароль змінено. Увійди знову.|Код хибний або застарів. Спробуй ще раз.|Відкрий Telegram і запусти бота. Підтвердь запит, лише якщо номер збігається.|Чекаємо підтвердження…|Підтвердь прив’язку й повернися сюди.|Прив’язано|Відкрити знову|Почати спочатку|Забагато спроб. Спробуй пізніше.|Час дії запиту минув.|Прив’язка доступна з|Підтримка ніколи не запитує пароль чи коди.|Доступ заборонено.|Поточний пароль RedSuns ID",
    "tr-TR": "RedSuns ID’ne önceden bağladığın hesabı seç.|Tarayıcıda bağlı Discord hesabına giriş yap, ardından 8 haneli kodu buraya gir.|Yeni şifre (8–128 karakter)|Yeni şifreyi tekrarla|Şifreler eşleşmiyor.|Şifre değişti. Tekrar giriş yap.|Kod geçersiz veya süresi dolmuş. Tekrar dene.|Telegram’ı aç ve botu başlat. Yalnızca istek numarası eşleşiyorsa onayla.|Onay bekleniyor…|Bağlantıyı onayla ve buraya dön.|Bağlandı|Yeniden aç|Baştan başla|Çok fazla deneme. Daha sonra tekrar dene.|İsteğin süresi doldu.|Hesap bağlama tarihi|Destek ekibi şifreni veya kodlarını asla istemez.|Erişim reddedildi.|Mevcut RedSuns ID şifresi",
    "nl-NL": "Kies een account dat al aan je RedSuns ID is gekoppeld.|Meld je in de browser aan met je gekoppelde Discord-account en voer hier de 8-cijferige code in.|Nieuw wachtwoord (8–128 tekens)|Herhaal het nieuwe wachtwoord|De wachtwoorden komen niet overeen.|Wachtwoord gewijzigd. Meld je opnieuw aan.|Ongeldige of verlopen code. Probeer het opnieuw.|Open Telegram en start de bot. Bevestig alleen als het aanvraagnummer klopt.|Wachten op bevestiging…|Bevestig de koppeling en kom hier terug.|Gekoppeld|Opnieuw openen|Opnieuw beginnen|Te veel pogingen. Probeer het later opnieuw.|De aanvraag is verlopen.|Koppelen mogelijk vanaf|De ondersteuning vraagt nooit om je wachtwoord of codes.|Toegang geweigerd.|Huidig wachtwoord van je RedSuns ID",
    "ja-JP": "RedSuns ID と連携済みのアカウントを選んでください。|ブラウザで連携済みの Discord アカウントにログインし、ここに8桁のコードを入力してください。|新しいパスワード（8～128文字）|新しいパスワードを再入力|パスワードが一致しません。|パスワードを変更しました。もう一度ログインしてください。|コードが無効か期限切れです。もう一度お試しください。|Telegram でボットを起動し、リクエスト番号が一致する場合のみ承認してください。|確認待ち…|連携を承認してからこの画面に戻ってください。|連携済み|もう一度開く|最初からやり直す|試行回数が多すぎます。後でもう一度お試しください。|このリクエストは期限切れです。|連携可能日時：|サポートがパスワードやコードを尋ねることはありません。|アクセスが拒否されました。|現在の RedSuns ID のパスワード",
    "ko-KR": "RedSuns ID에 이미 연결된 계정을 선택하세요.|브라우저에서 연결된 Discord 계정으로 로그인한 후 여기에 8자리 코드를 입력하세요.|새 비밀번호(8~128자)|새 비밀번호 다시 입력|비밀번호가 일치하지 않습니다.|비밀번호가 변경되었습니다. 다시 로그인하세요.|코드가 유효하지 않거나 만료되었습니다. 다시 시도하세요.|Telegram에서 봇을 시작하고 요청 번호가 일치할 때만 승인하세요.|확인 대기 중…|연결을 승인한 후 이 화면으로 돌아오세요.|연결됨|다시 열기|처음부터 다시 시작|시도 횟수가 너무 많습니다. 나중에 다시 시도하세요.|요청이 만료되었습니다.|연결 가능 일시:|고객 지원팀은 절대로 비밀번호나 코드를 묻지 않습니다.|접근이 거부되었습니다.|현재 RedSuns ID 비밀번호",
    "zh-CN": "请选择已关联到你的 RedSuns ID 的账号。|在浏览器中登录已关联的 Discord 账号，然后在此输入 8 位验证码。|新密码（8 至 128 个字符）|再次输入新密码|两次输入的密码不一致。|密码已更改，请重新登录。|验证码无效或已过期，请重试。|打开 Telegram，启动机器人，仅在请求编号一致时批准。|等待确认…|确认关联后，请返回此页面。|已关联|重新打开|重新开始|尝试次数过多，请稍后再试。|此请求已过期。|可关联时间：|客服绝不会索要你的密码或验证码。|访问被拒绝。|当前的 RedSuns ID 密码",
    "zh-TW": "請選擇已連結至你的 RedSuns ID 的帳號。|在瀏覽器中登入已連結的 Discord 帳號，然後在此輸入 8 位數驗證碼。|新密碼（8 至 128 個字元）|再次輸入新密碼|兩次輸入的密碼不一致。|密碼已變更，請重新登入。|驗證碼無效或已過期，請再試一次。|開啟 Telegram，啟動機器人，僅在請求編號相符時核准。|等待確認…|確認連結後，請返回此頁面。|已連結|重新開啟|重新開始|嘗試次數過多，請稍後再試。|此請求已過期。|可連結時間：|客服絕不會索取你的密碼或驗證碼。|存取遭拒。|目前的 RedSuns ID 密碼",
    "hi-IN": "अपने RedSuns ID से पहले से जुड़ा खाता चुनें।|ब्राउज़र में अपने जुड़े हुए Discord खाते से साइन इन करें और यहाँ 8 अंकों का कोड डालें।|नया पासवर्ड (8–128 अक्षर)|नया पासवर्ड फिर से डालें|पासवर्ड मेल नहीं खाते।|पासवर्ड बदल गया है। फिर से साइन इन करें।|कोड गलत है या उसकी समय सीमा खत्म हो गई है। फिर कोशिश करें।|Telegram खोलें, बॉट शुरू करें और अनुरोध संख्या मेल खाने पर ही मंज़ूरी दें।|पुष्टि का इंतज़ार है…|खाता जोड़ने की पुष्टि करें और फिर यहाँ लौटें।|जुड़ा हुआ|फिर से खोलें|फिर से शुरू करें|बहुत ज़्यादा कोशिशें हुई हैं। बाद में फिर कोशिश करें।|इस अनुरोध की समय सीमा खत्म हो गई है।|खाता जोड़ने की शुरुआत:|सहायता टीम कभी आपका पासवर्ड या कोड नहीं माँगती।|पहुँच अस्वीकृत।|RedSuns ID का मौजूदा पासवर्ड",
    "ar-SA": "اختر حسابًا مرتبطًا بالفعل بمعرّف RedSuns ID الخاص بك.|سجّل الدخول من المتصفح بحساب Discord المرتبط، ثم أدخل هنا الرمز المكوّن من 8 أرقام.|كلمة مرور جديدة (8–128 حرفًا)|أعد إدخال كلمة المرور الجديدة|كلمتا المرور غير متطابقتين.|تم تغيير كلمة المرور. سجّل الدخول مجددًا.|الرمز غير صالح أو منتهي الصلاحية. حاول مجددًا.|افتح Telegram وشغّل البوت، ولا توافق إلا إذا تطابق رقم الطلب.|بانتظار التأكيد…|أكّد الربط ثم عُد إلى هنا.|مرتبط|فتح مجددًا|البدء من جديد|محاولات كثيرة جدًا. حاول لاحقًا.|انتهت صلاحية هذا الطلب.|يتاح الربط اعتبارًا من|لن يطلب منك فريق الدعم كلمة المرور أو الرموز أبدًا.|رُفض الوصول.|كلمة المرور الحالية لمعرّف RedSuns ID"
  };
  const keys = "choose discord password repeat mismatch changed invalid telegram waiting confirm linked reopen restart slow expired next warning denied current".split(" ");
  const fields = (texts[L.tag] || texts["en-US"]).split("|");
  const words = Object.fromEntries(keys.map((key, i) => [key, fields[i]]));
  const t = key => words[key] || L.t(key);
  const profileMessages = {
    "en-US": ["Your RedSuns ID is ready. Sign in again to load your game profile.", "Contact support to link your game profile."],
    "ru-RU": ["RedSuns ID создан. Войди ещё раз, чтобы загрузить игровой профиль.", "Для привязки игрового профиля обратись в поддержку."],
    "de-DE": ["Deine RedSuns ID ist erstellt. Melde dich erneut an, um dein Spielprofil zu laden.", "Wende dich an den Support, um dein Spielprofil zu verknüpfen."],
    "fr-FR": ["Ton RedSuns ID est créé. Reconnecte-toi pour charger ton profil de jeu.", "Contacte le support pour associer ton profil de jeu."],
    "es-ES": ["Se ha creado tu RedSuns ID. Vuelve a iniciar sesión para cargar tu perfil.", "Contacta con soporte para vincular tu perfil de juego."],
    "pt-BR": ["Seu RedSuns ID foi criado. Entre novamente para carregar seu perfil.", "Contate o suporte para vincular seu perfil de jogo."],
    "pt-PT": ["O teu RedSuns ID foi criado. Inicia sessão novamente para carregar o teu perfil.", "Contacta o suporte para associar o teu perfil de jogo."],
    "it-IT": ["RedSuns ID creato. Accedi di nuovo per caricare il profilo di gioco.", "Contatta l'assistenza per collegare il profilo di gioco."],
    "pl-PL": ["Utworzono RedSuns ID. Zaloguj się ponownie, aby wczytać profil gry.", "Skontaktuj się z pomocą techniczną, aby połączyć profil gry."],
    "uk-UA": ["RedSuns ID створено. Увійди ще раз, щоб завантажити ігровий профіль.", "Для прив’язки ігрового профілю звернися до підтримки."],
    "tr-TR": ["RedSuns ID oluşturuldu. Oyun profilini yüklemek için tekrar giriş yap.", "Oyun profilini bağlamak için destek ekibiyle iletişime geç."],
    "nl-NL": ["Je RedSuns ID is aangemaakt. Meld je opnieuw aan om je spelprofiel te laden.", "Neem contact op met support om je spelprofiel te koppelen."],
    "ja-JP": ["RedSuns ID を作成しました。再度ログインしてゲームプロフィールを読み込んでください。", "ゲームプロフィールの連携はサポートにお問い合わせください。"],
    "ko-KR": ["RedSuns ID를 만들었습니다. 게임 프로필을 불러오려면 다시 로그인하세요.", "게임 프로필을 연결하려면 고객 지원에 문의하세요."],
    "zh-CN": ["RedSuns ID 已创建。请重新登录以加载游戏档案。", "请联系客服绑定游戏档案。"],
    "zh-TW": ["RedSuns ID 已建立。請重新登入以載入遊戲資料。", "請聯絡客服綁定遊戲資料。"],
    "hi-IN": ["RedSuns ID बन गई है। गेम प्रोफ़ाइल लोड करने के लिए फिर से साइन इन करें।", "गेम प्रोफ़ाइल जोड़ने के लिए सहायता टीम से संपर्क करें।"],
    "ar-SA": ["تم إنشاء RedSuns ID. سجّل الدخول مجددًا لتحميل ملفك في اللعبة.", "تواصل مع الدعم لربط ملفك في اللعبة."]
  };
  profileMessages["es-MX"] = profileMessages["es-ES"];
  const profile = profileMessages[L.tag] || profileMessages["en-US"];
  window.playerProfileNotice = reason => reason === "identity_link"
    ? t("created") + " · " + profile[1] : profile[0];
  window.playerAuthError = (status, code) => code === "identity_link" ? profile[1] :
    t(status === 429 || code === "registration_pending" ? "slow" : status === 403 ? "denied"
    : status === 401 ? "wrong_login" : !status || status >= 500 ? "io_down" : "failed");
  const telegram = "https://t.me/redsuns_exe";
  const discord = "https://discord.com/invite/39gawhPvsf";
  const verification = "/v1/account/verification";
  // A rejected player session is distinct from an expired OAuth challenge.
  const linkSignIn = () => ({
    "en-US":"Sign in to Brokestar again to link your account.",
    "ru-RU":"Чтобы привязать аккаунт, войди в Brokestar заново.",
    "de-DE":"Melde dich zum Verknüpfen erneut bei Brokestar an.",
    "fr-FR":"Reconnecte-toi à Brokestar pour associer ton compte.",
    "es-ES":"Vuelve a iniciar sesión en Brokestar para vincular tu cuenta.",
    "es-MX":"Vuelve a iniciar sesión en Brokestar para vincular tu cuenta.",
    "pt-BR":"Entre novamente no Brokestar para vincular sua conta.",
    "pt-PT":"Volta a iniciar sessão no Brokestar para associar a tua conta.",
    "ja-JP":"アカウントを連携するには、Brokestar に再度ログインしてください。",
    "it-IT":"Accedi di nuovo a Brokestar per collegare il tuo account.",
    "ko-KR":"계정을 연결하려면 Brokestar에 다시 로그인하세요.",
    "pl-PL":"Zaloguj się ponownie do Brokestar, aby połączyć konto.",
    "zh-CN":"请重新登录 Brokestar 以绑定账号。",
    "zh-TW":"請重新登入 Brokestar 以連結帳號。",
    "uk-UA":"Щоб прив’язати акаунт, увійди в Brokestar знову.",
    "tr-TR":"Hesabını bağlamak için Brokestar’a yeniden giriş yap.",
    "ar-SA":"سجّل الدخول إلى Brokestar مجددًا لربط حسابك.",
    "nl-NL":"Log opnieuw in bij Brokestar om je account te koppelen.",
    "hi-IN":"अपना खाता लिंक करने के लिए Brokestar में फिर से साइन इन करें।"
  })[L.tag] || t("login_h");
  const recovery = "/v1/auth/recovery/";
  const identity = "/v1/brokestar/identity/discord/";

  window.openPlayerLink = function (url) {
    const target = new URL(url);
    if (target.protocol !== "https:" || target.username || target.password || target.port ||
        !["discord.com", "t.me", "redsuns.ru"].includes(target.hostname)) throw new Error("Invalid link");
    if (window.BACKEND.inLauncher === false) {
      window.open(target.href, "_blank", "noopener,noreferrer");
    } else {
      window.BACKEND.send("acct:" + JSON.stringify({ external: target.href }));
    }
  };

  const style = document.createElement("style");
  style.textContent = `
    #bs-player {
      color-scheme:dark; box-sizing:border-box; width:min(94vw,490px); max-height:92vh;
      margin:auto; padding:clamp(18px, 3vw, 32px); background:#171719; border:1px solid var(--line);
      border-radius:20px; font:400 clamp(15px, 1vw, 18px)/1.5 var(--font);
      color:var(--ink); text-align:start; box-shadow:0 22px 85px #000a; overflow:auto; overscroll-behavior:contain;
    }
    #bs-player::backdrop { background:#000b; backdrop-filter:blur(8px) }
    #bs-player header { display:flex; align-items:center; justify-content:space-between; gap:12px; margin-bottom:16px }
    #bs-player small { color:var(--accent); letter-spacing:.1em; font-weight:700; font-size:.75em }
    #bs-player h2 { margin:3px 0 0; font-size:1.5em; line-height:1.25 }
    #bs-player p { margin:0; color:var(--soft); overflow-wrap:anywhere }
    #bs-player form { display:flex; flex-direction:column; gap:14px; margin:0 }
    #bs-player button { padding:11px 16px; min-height:44px; border-radius:10px; font:inherit; font-weight:650;
      color:var(--ink); background:#ffffff10; border:1px solid var(--line); text-align:center; cursor:pointer }
    #bs-player button:hover { background:#ffffff20 }
    #bs-player button[data-main] { color:var(--accent-ink); background:var(--accent) }
    #bs-player button[data-main]:hover { filter:brightness(1.07) }
    #bs-player button:disabled { opacity:.55; cursor:wait }
    #bs-player header button { font-size:24px; width:40px; min-height:40px; padding:0; flex:none }
    #bs-player label { display:grid; gap:6px; font-size:.92em; font-weight:600 }
    #bs-player input { font:inherit; font-size:17px; font-weight:500; border:1px solid #ffffff38; background:#0e0e10;
      color:white; padding:12px; width:100%; box-sizing:border-box; border-radius:10px }
    #bs-player :focus-visible { outline:2px solid var(--accent); outline-offset:2px }
    #bs-player input[inputmode=numeric], #bs-player output { direction:ltr; text-align:center; letter-spacing:.23em;
      font:700 1.45em/1.35 var(--font); font-variant-numeric:tabular-nums }
    #bs-player output { color:var(--accent) }
    #bs-player footer { display:flex; flex-wrap:wrap; gap:5px 16px; margin-top:14px }
    #bs-player footer button { padding:0; color:var(--accent); background:none; border:0; font-size:.9em }
    #bs-player footer button:hover { background:none; text-decoration:underline }
    #bs-player [role=alert] { color:var(--loss); margin-top:12px }
    #bs-player [role=status] { font-size:.9em; color:var(--soft); margin-top:12px }
    #bs-player :is([role=alert],[role=status],footer):empty { display:none }
  `;
  document.head.append(style);

  let live;
  function end() {
    const view = live;
    if (!view) return;
    live = null;
    clearTimeout(view.timer);
    view.dialog.close();
    view.dialog.remove();
  }
  window.addEventListener("keydown", event => {
    if (!live) return;
    event.stopImmediatePropagation();
    if (event.key === "Escape") {
      event.preventDefault();
      end();
    }
  }, true);
  window.addEventListener("pagehide", end);

  function screen(title) {
    end();
    const dialog = document.createElement("dialog");
    dialog.id = "bs-player";
    dialog.lang = L.tag;
    dialog.dir = L.dir;
    dialog.setAttribute("aria-labelledby", "bs-player-title");
    dialog.innerHTML = `<header><div><small dir="ltr">REDSUNS ID</small><h2 id="bs-player-title"></h2></div>
      <button type="button">×</button></header><form novalidate></form>
      <p role="status"></p><p role="alert"></p><footer></footer>`;
    const find = selector => dialog.querySelector(selector);
    find("h2").textContent = title;
    find("button").setAttribute("aria-label", t("close"));
    find("button").onclick = end;
    dialog.oncancel = event => { event.preventDefault(); end(); };
    const form = find("form");
    const add = (type, label, parent = form) => {
      const el = document.createElement(type);
      if (label) el.textContent = label;
      parent.append(el);
      return el;
    };
    const view = live = {
      dialog, form,
      button(label, click, footer = false) {
        const b = add("button", label, footer ? find("footer") : form);
        b.type = "button";
        b.onclick = click;
        return b;
      },
      submit(label, callback) {
        const b = add("button", label);
        b.type = "submit";
        b.dataset.main = "";
        form.onsubmit = event => {
          event.preventDefault();
          if (live === view && !b.disabled) callback();
        };
      },
      input(label, autocomplete) {
        const el = add("input", "", add("label", label));
        el.type = autocomplete === "one-time-code" ? "text" : "password";
        el.autocomplete = autocomplete;
        el.spellcheck = false;
        if (el.type === "text") { el.inputMode = "numeric"; el.placeholder = "00000000"; }
        if (el === find("input")) el.focus();
        return el;
      },
      note: text => add("p", text),
      code: text => add("output", text),
      status: text => { find("[role=status]").textContent = text; },
      error: text => { find("[role=alert]").textContent = text; },
      restart: callback => view.button(t("restart"), callback, true)
    };
    document.body.append(dialog);
    dialog.showModal();
    return view;
  }

  // Ignore late replies after cancellation, including replies to a previous
  // instance of the same flow. Only the current form may advance the dialog.
  async function request(view, call, success, kind) {
    if (live !== view || view.busy) return;
    view.busy = true;
    view.error("");
    view.status(t("waiting"));
    const buttons = view.dialog.querySelectorAll("form button, footer button");
    buttons.forEach(button => button.disabled = true);
    try {
      const result = await call();
      if (live === view) success(result);
    } catch (e) {
      if (live === view) {
        if (e.status === 401 && (kind === "link" || kind === "linkStatus")) return view.error(linkSignIn());
        const message = e.status === 429 ? "slow"
          : kind === "code" && [400, 401, 422].includes(e.status) ? "invalid"
          : kind === "telegram" && e.status === 400 ? "expired"
          : kind === "link" && e.status === 403 ? "wrong_login"
          : e.status === 403 ? "denied"
          : e.status === 401 ? "expired"
          : !e.status || e.status >= 500 ? "io_down" : "failed";
        view.error(t(message));
      }
    } finally {
      view.busy = false;
      if (live === view) {
        buttons.forEach(button => button.disabled = false);
        view.status("");
      }
    }
  }

  function changed(result) {
    const view = screen(t("done"));
    view.note(t("changed"));
    if (result.username) view.note("RedSuns ID · " + result.username);
    view.button(t("login_go"), () => {
      end();
      if (location.pathname.endsWith("/auth.html")) {
        location.hash = "login";
        location.reload();
      } else location.href = L.href("auth.html#login");
    }).dataset.main = "";
  }

  function newPassword(view) {
    const password = view.input(t("password"), "new-password");
    const repeat = view.input(t("repeat"), "new-password");
    return () => {
      const size = Array.from(password.value).length;
      if (size < 8 || size > 128) { view.error(t("password")); password.focus(); return; }
      if (password.value !== repeat.value) { view.error(t("mismatch")); repeat.focus(); return; }
      return password.value;
    };
  }

  function external(view, url) {
    const open = () => {
      try { window.openPlayerLink(url); return true; }
      catch { view.error(t("io_down")); return false; }
    };
    if (!open()) return false;
    view.button(t("reopen") + " ↗", open, true);
    return true;
  }

  const expired = seconds => Number(seconds) > 0 && Number(seconds) * 1000 <= Date.now();
  function discordFlow(purpose, onLogin) {
    const login = purpose === "login";
    const title = login ? t("discord_go") : t("forgot_h") + " · Discord";
    const intent = { game: "brokestar", purpose };
    const restart = () => discordFlow(purpose, onLogin);
    const loading = screen(title);
    loading.restart(restart);
    request(loading, () => BACKEND.post(identity + "start", { ...intent, lang: L.tag }), start => {
      if (!start.flowToken || !start.authorizationUrl) throw new Error();
      const view = screen(title);
      view.note(t("discord"));
      const pin = view.input(t("in_code"), "one-time-code");
      const read = login ? null : newPassword(view);
      view.submit(login ? t("login_go") : t("confirm_go"), () => {
        if (expired(start.expiresAt)) return view.error(t("expired"));
        const code = pin.value.replace(/[\s-]/g, "");
        if (!/^\d{8}$/.test(code)) { view.error(t("invalid")); pin.focus(); return; }
        const body = { ...intent, flowToken: start.flowToken, code };
        if (read) {
          body.newPassword = read();
          if (!body.newPassword) return;
        }
        request(view, () => BACKEND.post(identity + "finish", body), result => {
          if (!login) return changed(result);
          end();
          onLogin(result);
        }, "code");
      });
      view.restart(restart);
      external(view, start.authorizationUrl);
    });
  }
  window.playerDiscordLogin = onLogin => discordFlow("login", onLogin);

  // Avoid overlapping polls. Stop on expiry or a terminal reply.
  function waitFor(view, until, check, handle, linking = false) {
    const poll = async () => {
      if (live !== view) return;
      if (expired(until)) { view.status(""); view.error(t("expired")); return; }
      try {
        const data = await check();
        if (live !== view) return;
        view.error("");
        if (handle(data)) return;
      } catch (error) {
        if (live !== view) return;
        view.status("");
        if (error.status === 429) return view.error(t("slow"));
        if (linking && error.status === 401) return view.error(linkSignIn());
        if (linking && error.status === 403) return view.error(t("denied"));
        if (error.status === 401 || error.status === 403) return view.error(t("expired"));
        view.error(t("io_down"));
      }
      if (live === view) view.timer = setTimeout(poll, 3000);
    };
    view.status(t("waiting"));
    view.timer = setTimeout(poll, 2000);
  }

  function telegramRecovery() {
    const title = t("forgot_h") + " · Telegram";
    const loading = screen(title);
    loading.restart(telegramRecovery);
    request(loading, () => BACKEND.post(recovery + "start", { mode: "telegram" }), data => {
      const { challenge, pairingCode, telegramUrl, expiresIn } = data;
      if (!challenge || !telegramUrl || pairingCode == null) throw new Error();
      const until = Date.now() / 1000 + Number(expiresIn || 600);
      const view = screen(title);
      view.note(t("telegram"));
      view.code(String(pairingCode));
      view.restart(telegramRecovery);
      if (!external(view, telegramUrl)) return;
      waitFor(view, until, () => BACKEND.post(recovery + "status", { challenge }), result => {
        if (result.state === "expired") {
          view.status(""); view.error(t("expired")); return true;
        }
        if (result.state !== "confirmed") return false;
        const form = screen(title);
        if (result.username) form.note("RedSuns ID · " + result.username);
        const read = newPassword(form);
        form.submit(t("confirm_go"), () => {
          if (expired(until)) return form.error(t("expired"));
          const password = read();
          if (password) request(form, () => BACKEND.post(recovery + "finish", { challenge, password }), changed, "telegram");
        });
        form.restart(telegramRecovery);
        return true;
      });
    });
  }

  window.playerRecovery = function () {
    const view = screen(t("forgot_h"));
    view.note(t("choose"));
    view.button("Discord  ↗", () => discordFlow("recover"));
    view.button("Telegram  ↗", telegramRecovery);
    view.button(t("support"), window.playerSupport, true);
  };

  const names = { discord: "Discord", telegram: "Telegram" };
  function linkStatus(provider, state) {
    const name = names[provider];
    const title = t("link") + " · " + name;
    if (!state) throw new Error();
    if (state.linked) {
      const done = screen(name + " · " + t("linked"));
      done.button(t("close"), end).dataset.main = "";
      window.dispatchEvent(new CustomEvent("player-linked", { detail: { provider } }));
      return;
    }
    const view = screen(title);
    if (state.nextLinkAt && !expired(state.nextLinkAt)) {
      view.note(t("next") + " " + new Date(state.nextLinkAt * 1000).toLocaleString(L.tag));
      return;
    }
    const secret = view.input(t("current"), "current-password");
    view.submit(t("link") + " ↗", () => {
      if (!secret.value) return view.error(t("enter_pass"));
      request(view, () => BACKEND.post(verification + "/start", { provider, password: secret.value }), data => {
        const follow = screen(title);
        follow.note(t("confirm"));
        follow.restart(() => window.playerLink(provider));
        if (!external(follow, data.authorizationUrl)) return;
        waitFor(follow, data.expiresAt || Date.now() / 1000 + 600, () => BACKEND.get(verification), status => {
          if (!status.links?.[provider]?.linked) return false;
          linkStatus(provider, status.links[provider]);
          return true;
        }, true);
      }, "link");
    });
    view.button(t("forgot_link"), window.playerRecovery, true);
  }

  window.playerLink = function (provider) {
    const loading = screen(t("security"));
    loading.restart(() => window.playerLink(provider));
    request(loading, () => BACKEND.get(verification), ({ links }) => {
      if (Object.hasOwn(names, provider)) return linkStatus(provider, links[provider]);
      const view = screen(t("security"));
      for (const [id, name] of Object.entries(names)) {
        if (links[id]?.linked) view.note(name + " · " + t("linked"));
        else view.button(t("link") + " · " + name, () => linkStatus(id, links[id]));
      }
      view.button(t("forgot_h"), window.playerRecovery, true);
    }, "linkStatus");
  };

  window.playerSupport = function () {
    const view = screen(t("support"));
    view.note(t("warning"));
    view.button("Discord  ↗", () => window.openPlayerLink(discord));
    view.button("Telegram  ↗", () => window.openPlayerLink(telegram));
  };
})();
