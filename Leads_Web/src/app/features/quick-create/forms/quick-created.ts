/**
 * O que a gaveta precisa saber depois que o registro nasceu.
 *
 * A URL vem do formulário, e não de um mapa central: quem acabou de criar a entidade é quem
 * sabe onde ela mora. Um mapa `kind → rota` seria mais um lugar para a rota divergir do
 * roteador — foi assim que a busca global acumulou três rotas mortas.
 */
export interface QuickCreated {
  readonly label: string;
  readonly url: string;
}
