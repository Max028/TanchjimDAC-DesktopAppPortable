using System.Globalization;

namespace TanchjimDesk;

/// <summary>
/// Every user-visible string. Each T(...) lists the same text in this order:
/// Italian, English, Simplified Chinese, Japanese (first line), French, German, Spanish, Brazilian Portuguese (second line).
/// Priority: --lang=it|en|zh|ja|fr|de|es|pt on the command line, then the language chosen in the app (settings.json),
/// then Windows' display language; anything else falls back to English.
/// Strings are resolved once at startup, so changing language restarts the app.
/// Setting names follow the official TANCHJIM app where it has them.
/// </summary>
public static class L
{
    // Must stay first: static fields initialise in textual order.
    static readonly int Lang = Detect();

    static int Detect()
    {
        var forced = Environment.GetCommandLineArgs()
            .FirstOrDefault(a => a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase))?[7..];
        var chosen = Dac.AppSettings.Load().Language;
        var code = (forced ?? (chosen.Length > 0 ? chosen : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)).ToLowerInvariant();
        int index = Array.IndexOf(Dac.AppSettings.Languages, code);
        return index < 0 ? 1 : index;
    }

    /// <summary>Code of the language in use (see AppSettings.Languages).</summary>
    public static string Code => Dac.AppSettings.Languages[Lang];

    static string T(string it, string en, string zh, string ja, string fr, string de, string es, string pt) =>
        Lang switch { 0 => it, 2 => zh, 3 => ja, 4 => fr, 5 => de, 6 => es, 7 => pt, _ => en };

    /// <summary>Tag for the window's xml:lang (glyph forms for Han characters, hyphenation, quotes).</summary>
    public static readonly string Ietf = T("it-IT", "en-US", "zh-CN", "ja-JP", "fr-FR", "de-DE", "es-ES", "pt-BR");

    public static string F(string format, params object[] args) => string.Format(CultureInfo.InvariantCulture, format, args);

    // ---- window ----------------------------------------------------------------------------------
    public static readonly string Minimize = T(
        "Riduci a icona", "Minimize", "最小化", "最小化",
        "Réduire", "Minimieren", "Minimizar", "Minimizar");
    public static readonly string Maximize = T(
        "Ingrandisci", "Maximize", "最大化", "最大化",
        "Agrandir", "Maximieren", "Maximizar", "Maximizar");
    public static readonly string Restore = T(
        "Ripristina", "Restore", "还原", "元に戻す",
        "Restaurer", "Wiederherstellen", "Restaurar", "Restaurar");
    public static readonly string Close = T(
        "Chiudi", "Close", "关闭", "閉じる",
        "Fermer", "Schließen", "Cerrar", "Fechar");
    public static readonly string LanguageTitle = T(
        "Lingua", "Language", "语言", "言語",
        "Langue", "Sprache", "Idioma", "Idioma");
    public static readonly string SystemLanguage = T(
        "Lingua di sistema", "System language", "跟随系统", "システムの言語",
        "Langue du système", "Systemsprache", "Idioma del sistema", "Idioma do sistema");

    // ---- settings menu and notification area ------------------------------------------------------
    public static readonly string SettingsTitle = T(
        "Impostazioni", "Settings", "设置", "設定",
        "Paramètres", "Einstellungen", "Ajustes", "Configurações");
    public static readonly string CloseToTray = T(
        "Alla chiusura resta nell'area di notifica", "Keep running in the tray when closed", "关闭后保留在系统托盘", "閉じてもタスクトレイに常駐",
        "Rester dans la zone de notification à la fermeture", "Beim Schließen im Infobereich weiterlaufen",
        "Seguir en la bandeja al cerrar", "Continuar na bandeja ao fechar");
    public static readonly string StartWithWindows = T(
        "Avvia con Windows", "Start with Windows", "开机时启动", "Windows の起動時に開始",
        "Lancer au démarrage de Windows", "Mit Windows starten", "Iniciar con Windows", "Iniciar com o Windows");
    public static readonly string VolumeHotkeys = T(
        "Tasti rapidi volume (Ctrl+Alt+↑/↓)", "Volume hotkeys (Ctrl+Alt+↑/↓)", "音量快捷键（Ctrl+Alt+↑/↓）", "音量ホットキー（Ctrl+Alt+↑/↓）",
        "Raccourcis de volume (Ctrl+Alt+↑/↓)", "Lautstärke-Tastenkürzel (Strg+Alt+↑/↓)",
        "Atajos de volumen (Ctrl+Alt+↑/↓)", "Atalhos de volume (Ctrl+Alt+↑/↓)");
    public static readonly string ErrHotkeysTaken = T(
        "Ctrl+Alt+↑/↓ sono già usati da un'altra app.", "Ctrl+Alt+Up/Down are already used by another app.",
        "Ctrl+Alt+↑/↓ 已被其他应用占用。", "Ctrl+Alt+↑/↓ は他のアプリで使用中です。",
        "Ctrl+Alt+↑/↓ sont déjà utilisés par une autre app.", "Strg+Alt+↑/↓ werden bereits von einer anderen App verwendet.",
        "Ctrl+Alt+↑/↓ ya los usa otra app.", "Ctrl+Alt+↑/↓ já estão em uso por outro app.");
    public static readonly string TrayOpen = T(
        "Apri Tanchjim Desk", "Open Tanchjim Desk", "打开 Tanchjim Desk", "Tanchjim Desk を開く",
        "Ouvrir Tanchjim Desk", "Tanchjim Desk öffnen", "Abrir Tanchjim Desk", "Abrir o Tanchjim Desk");
    public static readonly string TrayExit = T(
        "Esci", "Exit", "退出", "終了",
        "Quitter", "Beenden", "Salir", "Sair");

    // ---- device and status ------------------------------------------------------------------------
    public static readonly string Searching = T(
        "Ricerca del DAC…", "Looking for the DAC…", "正在查找 DAC…", "DAC を検索中…",
        "Recherche du DAC…", "DAC wird gesucht…", "Buscando el DAC…", "Procurando o DAC…");
    public static readonly string ConnectDac = T(
        "Collega un TANCHJIM LUNA o SPACE", "Plug in a TANCHJIM LUNA or SPACE", "请连接 TANCHJIM LUNA 或 SPACE", "TANCHJIM LUNA または SPACE を接続してください",
        "Branchez un TANCHJIM LUNA ou SPACE", "TANCHJIM LUNA oder SPACE anschließen",
        "Conecta un TANCHJIM LUNA o SPACE", "Conecte um TANCHJIM LUNA ou SPACE");
    public static readonly string ReadingSettings = T(
        "Lettura delle impostazioni…", "Reading settings…", "正在读取设置…", "設定を読み込み中…",
        "Lecture des réglages…", "Einstellungen werden gelesen…", "Leyendo los ajustes…", "Lendo as configurações…");
    public static readonly string Connected = T(
        "Connesso", "Connected", "已连接", "接続済み",
        "Connecté", "Verbunden", "Conectado", "Conectado");
    public static readonly string Unverified = T(
        "Modello non ancora provato su un dispositivo reale", "Model not yet tested on a real unit",
        "此型号尚未在实机上测试", "この機種は実機でまだテストされていません",
        "Modèle pas encore testé sur un appareil réel", "Modell noch nicht an einem echten Gerät getestet",
        "Modelo aún no probado en un equipo real", "Modelo ainda não testado em um aparelho real");
    public static readonly string Simulation = T(
        "Simulazione · nessun DAC collegato, nessun comando inviato", "Simulation · no DAC connected, nothing is sent",
        "模拟模式 · 未连接 DAC，不发送任何指令", "シミュレーション · DAC 未接続、コマンドは送信されません",
        "Simulation · aucun DAC branché, rien n'est envoyé", "Simulation · kein DAC angeschlossen, es wird nichts gesendet",
        "Simulación · sin DAC conectado, no se envía nada", "Simulação · nenhum DAC conectado, nada é enviado");
    public static readonly string Standby = T(
        "Nessuna riproduzione", "Not playing", "未播放", "再生していません",
        "Pas de lecture", "Keine Wiedergabe", "Sin reproducción", "Nada tocando");
    public static readonly string Firmware = T(
        "Firmware {0}", "Firmware {0}", "固件 {0}", "ファームウェア {0}",
        "Firmware {0}", "Firmware {0}", "Firmware {0}", "Firmware {0}");

    // ---- volume and limit -------------------------------------------------------------------------
    public static readonly string CurrentVolume = T(
        "Volume attuale", "Current volume", "当前音量", "現在の音量",
        "Volume actuel", "Aktuelle Lautstärke", "Volumen actual", "Volume atual");
    public static readonly string VolumeName = T(
        "Volume", "Volume", "音量", "音量",
        "Volume", "Lautstärke", "Volumen", "Volume");
    public static readonly string HalfDbDown = T(
        "Abbassa di 0,5 dB", "0.5 dB quieter", "降低 0.5 dB", "0.5 dB 下げる",
        "Baisser de 0,5 dB", "0,5 dB leiser", "Bajar 0,5 dB", "Diminuir 0,5 dB");
    public static readonly string HalfDbUp = T(
        "Alza di 0,5 dB", "0.5 dB louder", "提高 0.5 dB", "0.5 dB 上げる",
        "Monter de 0,5 dB", "0,5 dB lauter", "Subir 0,5 dB", "Aumentar 0,5 dB");
    public static readonly string LimitTitle = T(
        "Limite volume", "Volume limit", "音量上限", "音量制限",
        "Limite de volume", "Lautstärkegrenze", "Límite de volumen", "Limite de volume");
    public static readonly string LimitName = T(
        "Limite massimo del volume", "Maximum volume limit", "最大音量上限", "最大音量の制限",
        "Limite maximale du volume", "Maximale Lautstärke", "Límite máximo de volumen", "Limite máximo de volume");
    public static readonly string LimitHint = T(
        "Il volume non può superare questo livello: l'app lo riporta sotto il limite entro un secondo.",
        "The volume cannot go above this step: the app pulls it back under the limit within a second.",
        "音量不会超过此档位：超出时应用会在一秒内将其拉回上限以下。",
        "音量はこの段階を超えません。超えた場合、アプリが 1 秒以内に制限内へ戻します。",
        "Le volume ne peut pas dépasser ce niveau : l'app le ramène sous la limite en moins d'une seconde.",
        "Die Lautstärke kann diese Stufe nicht überschreiten: Die App senkt sie innerhalb einer Sekunde wieder unter die Grenze.",
        "El volumen no puede superar este nivel: la app lo devuelve bajo el límite en menos de un segundo.",
        "O volume não pode passar deste nível: o app o traz de volta para baixo do limite em até um segundo.");

    // ---- settings list (names follow the official app) --------------------------------------------
    public static readonly string SampleRateRow = T(
        "Frequenza di campionamento", "Sampling rate", "采样率", "サンプリングレート",
        "Fréquence d'échantillonnage", "Abtastrate", "Frecuencia de muestreo", "Taxa de amostragem");
    public static readonly string GainRow = T(
        "Guadagno", "Gain", "增益", "ゲイン",
        "Gain", "Verstärkung", "Ganancia", "Ganho");
    public static readonly string FilterRow = T(
        "Filtro", "Wave filter", "滤波器", "フィルター",
        "Filtre", "Filter", "Filtro", "Filtro");
    public static readonly string DacModeRow = T(
        "Modalità DAC", "DAC mode", "DAC 模式", "DAC モード",
        "Mode DAC", "DAC-Modus", "Modo DAC", "Modo DAC");
    public static readonly string LightingRow = T(
        "Illuminazione", "Lighting", "灯光", "ライト",
        "Éclairage", "Beleuchtung", "Iluminación", "Iluminação");
    public static readonly string GainLow = T(
        "Guadagno basso 2 Vrms", "Low gain 2 Vrms", "低增益 2Vrms", "低ゲイン 2Vrms",
        "Gain faible 2 Vrms", "Niedrige Verstärkung 2 Vrms", "Ganancia baja 2 Vrms", "Ganho baixo 2 Vrms");
    public static readonly string GainHigh = T(
        "Guadagno alto 4 Vrms", "High gain 4 Vrms", "高增益 4Vrms", "高ゲイン 4Vrms",
        "Gain élevé 4 Vrms", "Hohe Verstärkung 4 Vrms", "Ganancia alta 4 Vrms", "Ganho alto 4 Vrms");
    public static readonly string[] Filters =
    [
        T("Bassa latenza, taglio veloce ripido", "Low latency fast steep roll-off", "低延迟快速陡峭滚降", "低遅延・高速急峻ロールオフ",
          "Faible latence, coupure rapide et raide", "Geringe Latenz, schneller steiler Abfall",
          "Baja latencia, caída rápida y pronunciada", "Baixa latência, queda rápida e íngreme"),
        T("Taglio veloce con compensazione di fase", "Fast roll-off with phase compensation", "带相位补偿的快速滚降", "位相補償付き高速ロールオフ",
          "Coupure rapide avec compensation de phase", "Schneller Abfall mit Phasenkompensation",
          "Caída rápida con compensación de fase", "Queda rápida com compensação de fase"),
        T("Bassa latenza, taglio lento", "Low latency slow roll-off", "低延迟慢速滚降", "低遅延・低速ロールオフ",
          "Faible latence, coupure lente", "Geringe Latenz, langsamer Abfall",
          "Baja latencia, caída lenta", "Baixa latência, queda lenta"),
        T("Taglio lento con compensazione di fase", "Slow roll-off with phase compensation", "带相位补偿的慢速滚降", "位相補償付き低速ロールオフ",
          "Coupure lente avec compensation de phase", "Langsamer Abfall mit Phasenkompensation",
          "Caída lenta con compensación de fase", "Queda lenta com compensação de fase"),
        T("NOS, senza sovracampionamento", "Non over-sampling filter", "NOS 非过采样滤波器", "NOS（ノンオーバーサンプリング）",
          "NOS, sans suréchantillonnage", "NOS, ohne Oversampling",
          "NOS, sin sobremuestreo", "NOS, sem sobreamostragem")
    ];
    public static readonly string LightOn = T(
        "Acceso", "On", "开启", "オン",
        "Allumé", "Ein", "Encendido", "Ligado");
    public static readonly string LightOff = T(
        "Spento", "Off", "关闭", "オフ",
        "Éteint", "Aus", "Apagado", "Desligado");

    // ---- DRE and balance --------------------------------------------------------------------------
    public static readonly string DreRow = T(
        "Ottimizzazione DRE del DAC", "DAC DRE optimization", "DAC DRE 优化", "DAC DRE 最適化",
        "Optimisation DRE du DAC", "DAC-DRE-Optimierung", "Optimización DRE del DAC", "Otimização DRE do DAC");
    public static readonly string DreHint = T(
        "Il chip CS431xx ha una funzione DRE (Dynamic Range Enhancement) che amplia la gamma dinamica ma può peggiorare la " +
        "distorsione nei test multitono. TANCHJIM l'ha ottimizzata: con il DRE ottimizzato attivo la gamma dinamica ai bassi " +
        "livelli resta ampia senza quel peggioramento.",
        "The CS431xx chip has a Dynamic Range Enhancement (DRE) function that widens dynamic range but can worsen distortion " +
        "in multi-tone tests. TANCHJIM tuned it: with the optimized DRE on, low-level dynamic range stays wide without that penalty.",
        "CS431xx 芯片内置 DRE（动态范围增强）功能，可扩展动态范围，但在多音测试中可能使失真变差。TANCHJIM 对其进行了优化：" +
        "开启优化后的 DRE，可在低电平下保持宽广的动态范围，且不会出现上述失真劣化。",
        "CS431xx チップには DRE（ダイナミックレンジ・エンハンスメント）機能があり、ダイナミックレンジを広げますが、" +
        "マルチトーン試験で歪みが悪化することがあります。TANCHJIM はこれを最適化しました。最適化 DRE をオンにすると、" +
        "低レベルでも広いダイナミックレンジを保ち、その悪化は起きません。",
        "La puce CS431xx dispose d'une fonction DRE (Dynamic Range Enhancement) qui élargit la plage dynamique mais peut dégrader " +
        "la distorsion lors des tests multitons. TANCHJIM l'a optimisée : avec le DRE optimisé activé, la plage dynamique reste " +
        "large à bas niveau, sans cette dégradation.",
        "Der CS431xx-Chip hat eine DRE-Funktion (Dynamic Range Enhancement), die den Dynamikumfang erweitert, aber die Verzerrung " +
        "in Mehrtontests verschlechtern kann. TANCHJIM hat sie optimiert: Mit eingeschalteter optimierter DRE bleibt der " +
        "Dynamikumfang bei niedrigem Pegel groß, ohne diese Verschlechterung.",
        "El chip CS431xx tiene una función DRE (Dynamic Range Enhancement) que amplía el rango dinámico pero puede empeorar la " +
        "distorsión en pruebas multitono. TANCHJIM la optimizó: con el DRE optimizado activado, el rango dinámico se mantiene " +
        "amplio a bajo nivel sin ese empeoramiento.",
        "O chip CS431xx tem uma função DRE (Dynamic Range Enhancement) que amplia a faixa dinâmica, mas pode piorar a distorção " +
        "em testes multitom. A TANCHJIM a otimizou: com o DRE otimizado ligado, a faixa dinâmica continua ampla em níveis baixos " +
        "sem essa piora.");
    public static readonly string DreNeedsFirmware = T(
        "Richiede il firmware {0} o successivo (installato: {1}).", "Needs firmware {0} or later (installed: {1}).",
        "需要固件 {0} 或更高版本（当前：{1}）。", "ファームウェア {0} 以降が必要です（現在：{1}）。",
        "Nécessite le firmware {0} ou ultérieur (installé : {1}).", "Benötigt Firmware {0} oder neuer (installiert: {1}).",
        "Requiere el firmware {0} o posterior (instalado: {1}).", "Requer o firmware {0} ou posterior (instalado: {1}).");
    public static readonly string ChannelBalance = T(
        "Bilanciamento canali", "Channel balance", "声道平衡", "チャンネルバランス",
        "Balance des canaux", "Kanalbalance", "Balance de canales", "Balanço dos canais");
    public static readonly string BalanceName = T(
        "Bilanciamento sinistra/destra", "Left/right balance", "左右平衡", "左右バランス",
        "Balance gauche/droite", "Links/Rechts-Balance", "Balance izquierda/derecha", "Balanço esquerda/direita");
    public static readonly string BalanceLeft = T(
        "Sposta verso sinistra di 0,5 dB", "0.5 dB towards the left", "向左调整 0.5 dB", "左へ 0.5 dB",
        "0,5 dB vers la gauche", "0,5 dB nach links", "0,5 dB hacia la izquierda", "0,5 dB para a esquerda");
    public static readonly string BalanceRight = T(
        "Sposta verso destra di 0,5 dB", "0.5 dB towards the right", "向右调整 0.5 dB", "右へ 0.5 dB",
        "0,5 dB vers la droite", "0,5 dB nach rechts", "0,5 dB hacia la derecha", "0,5 dB para a direita");
    public static readonly string Center = T(
        "Centro", "Center", "居中", "中央",
        "Centre", "Mitte", "Centro", "Centro");
    public static readonly string BalanceTowardLeft = T(
        "Verso sinistra · {0:0.0} dB", "Towards the left · {0:0.0} dB", "偏左 · {0:0.0} dB", "左寄り · {0:0.0} dB",
        "Vers la gauche · {0:0.0} dB", "Nach links · {0:0.0} dB", "Hacia la izquierda · {0:0.0} dB", "Para a esquerda · {0:0.0} dB");
    public static readonly string BalanceTowardRight = T(
        "Verso destra · {0:0.0} dB", "Towards the right · {0:0.0} dB", "偏右 · {0:0.0} dB", "右寄り · {0:0.0} dB",
        "Vers la droite · {0:0.0} dB", "Nach rechts · {0:0.0} dB", "Hacia la derecha · {0:0.0} dB", "Para a direita · {0:0.0} dB");

    // ---- errors -----------------------------------------------------------------------------------
    public static readonly string ErrHidBusy = T(
        "Il DAC è in uso da un'altra app che ne blocca il controllo. Chiudila e riprova.",
        "Another app is holding the DAC's control interface. Close it and try again.",
        "另一个应用占用了 DAC 的控制接口。请关闭该应用后重试。",
        "別のアプリが DAC の制御インターフェースを使用中です。そのアプリを閉じてから再試行してください。",
        "Une autre app bloque l'interface de contrôle du DAC. Fermez-la et réessayez.",
        "Eine andere App belegt die Steuerschnittstelle des DAC. Schließen Sie sie und versuchen Sie es erneut.",
        "Otra app está usando la interfaz de control del DAC. Ciérrala y vuelve a intentarlo.",
        "Outro app está usando a interface de controle do DAC. Feche-o e tente de novo.");
    public static readonly string ErrCommand = T(
        "Impossibile inviare il comando al DAC.", "Could not send the command to the DAC.", "无法向 DAC 发送指令。", "DAC にコマンドを送信できませんでした。",
        "Impossible d'envoyer la commande au DAC.", "Der Befehl konnte nicht an den DAC gesendet werden.",
        "No se pudo enviar el comando al DAC.", "Não foi possível enviar o comando ao DAC.");
    public static readonly string ErrRead = T(
        "Impossibile leggere la risposta del DAC.", "Could not read the DAC's reply.", "无法读取 DAC 的响应。", "DAC の応答を読み取れませんでした。",
        "Impossible de lire la réponse du DAC.", "Die Antwort des DAC konnte nicht gelesen werden.",
        "No se pudo leer la respuesta del DAC.", "Não foi possível ler a resposta do DAC.");
    public static readonly string ErrNoReply = T(
        "Il DAC non ha risposto al comando 0x{0:X2}.", "The DAC did not answer command 0x{0:X2}.",
        "DAC 未响应指令 0x{0:X2}。", "DAC がコマンド 0x{0:X2} に応答しませんでした。",
        "Le DAC n'a pas répondu à la commande 0x{0:X2}.", "Der DAC hat auf Befehl 0x{0:X2} nicht geantwortet.",
        "El DAC no respondió al comando 0x{0:X2}.", "O DAC não respondeu ao comando 0x{0:X2}.");
    public static readonly string ErrDisconnected = T(
        "DAC scollegato.", "DAC disconnected.", "DAC 已断开。", "DAC が切断されました。",
        "DAC débranché.", "DAC getrennt.", "DAC desconectado.", "DAC desconectado.");
    public static readonly string ErrConnectionLost = T(
        "Connessione persa: {0}", "Connection lost: {0}", "连接已断开：{0}", "接続が切れました：{0}",
        "Connexion perdue : {0}", "Verbindung verloren: {0}", "Conexión perdida: {0}", "Conexão perdida: {0}");
    public static readonly string ErrBadSettings = T(
        "Il DAC ha restituito impostazioni non valide.", "The DAC returned invalid settings.",
        "DAC 返回了无效的设置。", "DAC から無効な設定が返されました。",
        "Le DAC a renvoyé des réglages invalides.", "Der DAC hat ungültige Einstellungen zurückgegeben.",
        "El DAC devolvió ajustes no válidos.", "O DAC retornou configurações inválidas.");
    public static readonly string ErrLimitRejected = T(
        "Il DAC non ha accettato il limite di volume.", "The DAC did not accept the volume limit.",
        "DAC 未接受音量上限。", "DAC が音量制限を受け付けませんでした。",
        "Le DAC n'a pas accepté la limite de volume.", "Der DAC hat die Lautstärkegrenze nicht übernommen.",
        "El DAC no aceptó el límite de volumen.", "O DAC não aceitou o limite de volume.");
    public static readonly string ErrConnectFirst = T(
        "Collega prima il DAC.", "Connect the DAC first.", "请先连接 DAC。", "先に DAC を接続してください。",
        "Branchez d'abord le DAC.", "Schließen Sie zuerst den DAC an.", "Conecta primero el DAC.", "Conecte o DAC primeiro.");
    public static readonly string ErrSaveSettings = T(
        "Impossibile salvare le impostazioni: {0}", "Could not save settings: {0}", "无法保存设置：{0}", "設定を保存できませんでした：{0}",
        "Impossible d'enregistrer les réglages : {0}", "Einstellungen konnten nicht gespeichert werden: {0}",
        "No se pudieron guardar los ajustes: {0}", "Não foi possível salvar as configurações: {0}");
}
