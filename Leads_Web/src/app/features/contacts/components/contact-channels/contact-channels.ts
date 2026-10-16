import { Component, computed, input } from '@angular/core';

interface Channel {
  readonly kind: 'email' | 'phone' | 'whatsapp';
  readonly label: string;
  readonly value: string;
  readonly href: string;
  readonly action: string;
  readonly external: boolean;
}

/**
 * Os canais do contato.
 *
 * E-mail, telefone e WhatsApp são dado cadastral, não gatilho de automação: o valor fica
 * visível e copiável, e o link abre a ferramenta da própria pessoa. Um botão que só dissesse
 * "WhatsApp" esconderia o número e sugeriria que o CRM manda a mensagem — não manda.
 *
 * Canal ausente não vira campo vazio: quando o CRM não tem o dado, ele diz que não tem. Nada
 * é inventado a partir de outro campo, exceto o WhatsApp, que cai para o telefone quando não
 * há número próprio — é o mesmo número, e a operação já usava assim.
 */
@Component({
  selector: 'app-contact-channels',
  templateUrl: './contact-channels.html',
  styleUrl: './contact-channels.scss',
})
export class ContactChannels {
  readonly email = input<string | null | undefined>();
  readonly phone = input<string | null | undefined>();
  readonly whatsApp = input<string | null | undefined>();

  protected readonly channels = computed<readonly Channel[]>(() => {
    const list: Channel[] = [];

    const email = this.email()?.trim();
    if (email) {
      list.push({
        kind: 'email',
        label: 'E-mail',
        value: email,
        href: `mailto:${email}`,
        action: 'Escrever',
        external: false,
      });
    }

    const phone = this.phone()?.trim();
    if (phone) {
      list.push({
        kind: 'phone',
        label: 'Telefone',
        value: phone,
        href: `tel:${digits(phone)}`,
        action: 'Ligar',
        external: false,
      });
    }

    const whatsApp = this.whatsApp()?.trim() || phone;
    if (whatsApp) {
      list.push({
        kind: 'whatsapp',
        label: 'WhatsApp',
        value: whatsApp,
        href: `https://wa.me/${digits(whatsApp)}`,
        action: 'Abrir conversa',
        external: true,
      });
    }

    return list;
  });
}

function digits(value: string | null | undefined): string {
  return value?.replace(/\D/g, '') ?? '';
}
