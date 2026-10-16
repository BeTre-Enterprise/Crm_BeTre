/*
 * Aplica o tema antes da primeira pintura, evitando o flash de tema incorreto
 * (Leads_Web#3).
 *
 * Precisa ser um arquivo servido pela própria origem: a CSP de produção usa
 * `script-src 'self'`, então um script inline no index.html seria bloqueado.
 *
 * A chave lida aqui é apenas um **cache de bootstrap**, não a preferência do usuário.
 * A preferência real vive namespaced por usuário em `betre:user-preferences:<id>` e é
 * aplicada por `ThemeService` assim que a sessão resolve. O cache existe porque, antes
 * do boot, ainda não se sabe qual usuário vai autenticar; ele é reescrito a cada
 * mudança de tema e removido no logout.
 */
(function () {
  var BOOTSTRAP_KEY = 'betre:theme';
  var VALID = { dark: true, light: true, system: true };

  var preference = 'dark';
  try {
    var stored = window.localStorage.getItem(BOOTSTRAP_KEY);
    if (stored && VALID[stored]) preference = stored;
  } catch (error) {
    // localStorage indisponível (janela privada, cookies bloqueados): o padrão vale.
    void error;
  }

  var resolved = preference;
  if (preference === 'system') {
    resolved =
      window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches
        ? 'light'
        : 'dark';
  }

  var root = document.documentElement;
  root.setAttribute('data-theme', preference);
  root.style.colorScheme = resolved;

  var themeColor = document.querySelector('meta[name="theme-color"]');
  if (themeColor) themeColor.setAttribute('content', resolved === 'light' ? '#f2f2f2' : '#0d0d0d');
})();
