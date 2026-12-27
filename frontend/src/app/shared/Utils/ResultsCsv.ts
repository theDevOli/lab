import { Utils } from './Utils';
import { IResult } from '../interfaces/IResult.interface';
import { IParameterGet } from '../api-contracts/IParameterGet.interface';
import { IProtocolDetails } from '../interfaces/IProtocolDetails.interface';

export interface IProtocolResults {
  protocolId: string;
  results: IResult[];
}

export interface IResultsFile {
  items: IProtocolResults[];
  errors: string[];
  // Protocolos que já têm resultados e serão substituídos.
  replaced: string[];
  ignoredColumns: string[];
}

interface IColumn {
  title: string;
  parameterId: number;
  key: 'valueA' | 'valueB' | 'valueC';
}

const PROTOCOL = 'Protocolo';
const CLIENT = 'Cliente';

export class ResultsCsv {
  static getColumns(parameters: IParameterGet[]): IColumn[] {
    const parts = ['valor inicial', 'valor final', 'volume da amostra'];
    const keys = ['valueA', 'valueB', 'valueC'] as const;

    return parameters.flatMap(({ parameterId, parameterName, inputQuantity }) =>
      keys.slice(0, inputQuantity).map((key, index) => ({
        title:
          inputQuantity === 1
            ? parameterName
            : `${parameterName} (${parts[index]})`,
        parameterId,
        key,
      }))
    );
  }

  // O BOM e o ponto e vírgula fazem o Excel em português abrir em colunas.
  static buildTemplate(
    parameters: IParameterGet[],
    protocols: IProtocolDetails[]
  ): string {
    const columns = this.getColumns(parameters);
    const quote = (text: string) => `"${text.replace(/"/g, '""')}"`;
    const rows = protocols.map((protocol) => [
      // Sem a fórmula, o Excel leria 0001/2026 como uma data.
      `="${protocol.protocolId}"`,
      // Um nome iniciado por estes sinais viraria fórmula na planilha.
      quote(protocol.clientName.replace(/^(?=[=+\-@\t\r])/, "'")),
      ...columns.map(() => ''),
    ]);
    const header = [PROTOCOL, CLIENT, ...columns.map(({ title }) => title)];

    return (
      '\ufeff' +
      [header.map(quote), ...rows].map((row) => row.join(';')).join('\r\n')
    );
  }

  // O Excel salva tanto em UTF-8 quanto na codificação antiga do Windows.
  static decode(bytes: ArrayBuffer): string {
    try {
      return new TextDecoder('utf-8', { fatal: true }).decode(bytes);
    } catch {
      return new TextDecoder('windows-1252').decode(bytes);
    }
  }

  static read(
    text: string,
    catalogId: number,
    parameters: IParameterGet[],
    protocols: IProtocolDetails[],
    year: number
  ): IResultsFile {
    const file: IResultsFile = {
      items: [],
      errors: [],
      replaced: [],
      ignoredColumns: [],
    };
    const [header, ...lines] = this.parse(text);
    if (!header) return { ...file, errors: ['O arquivo está vazio.'] };

    const columns = this.getColumns(parameters);
    const titles = header.cells.map((cell) => this.toKey(cell));
    const wanted = [PROTOCOL, ...columns.map(({ title }) => title)];

    for (const title of wanted) {
      const count = titles.filter((other) => other === this.toKey(title)).length;
      if (count === 0) file.errors.push(`Falta a coluna "${title}".`);
      if (count > 1) file.errors.push(`A coluna "${title}" está repetida.`);
    }
    if (file.errors.length > 0) return file;

    const known = [...wanted, CLIENT].map((title) => this.toKey(title));
    file.ignoredColumns = header.cells.filter(
      (cell, index) => cell && !known.includes(titles[index])
    );
    const cellOf = (cells: string[], title: string) =>
      cells[titles.indexOf(this.toKey(title))] ?? '';
    const seen = new Set<string>();

    for (const { cells, line } of lines) {
      const values = columns.map((column) => cellOf(cells, column.title));
      // Linha do modelo que ainda não foi preenchida.
      if (values.every((value) => !value)) continue;

      const protocolId = this.toProtocolId(cellOf(cells, PROTOCOL));
      const fail = (reason: string) =>
        file.errors.push(`Linha ${line}, ${protocolId || 'sem protocolo'}: ${reason}`);
      const protocol = protocols.find((item) => item.protocolId === protocolId);

      if (!protocol) {
        fail(`protocolo não encontrado em ${year}.`);
        continue;
      }
      if (protocol.details.catalogId !== catalogId) {
        fail('o protocolo é de outro tipo de laudo.');
        continue;
      }
      if (seen.has(protocolId)) {
        fail('o protocolo está repetido no arquivo.');
        continue;
      }
      seen.add(protocolId);

      const results = new Map<number, IResult>();
      columns.forEach((column, index) => {
        const value = this.toNumber(values[index]);
        if (typeof value === 'string') {
          fail(`${column.title}: ${value}`);
          return;
        }
        results.set(column.parameterId, {
          ...(results.get(column.parameterId) as IResult),
          parameterId: column.parameterId,
          [column.key]: value,
        });
      });
      file.items.push({ protocolId, results: [...results.values()] });
      if (protocol.details.results?.length) file.replaced.push(protocolId);
    }

    if (file.items.length === 0 && file.errors.length === 0)
      file.errors.push('Nenhuma linha tem resultados preenchidos.');
    return file;
  }

  // Devolve o número ou o motivo de não poder lê-lo.
  static toNumber(text: string): number | string {
    if (!text) return 'preencha o valor. Para não detectado, use 0.';
    // 1.234 seria mil em português e pouco mais de um em inglês.
    if (/^[1-9]\d{0,2}\.\d{3}$/.test(text))
      return `"${text}" é ambíguo. Escreva ${text.replace('.', '')} ou ${text.replace('.', ',')}.`;

    const plain = /^\d{1,3}(\.\d{3})+,\d+$/.test(text)
      ? text.replace(/\./g, '')
      : text;
    return /^\d+([.,]\d+)?$/.test(plain)
      ? Number(plain.replace(',', '.'))
      : `"${text}" não é um número válido.`;
  }

  private static toProtocolId(text: string): string {
    return text.replace(
      /^(\d{1,4})\/(\d{4})$/,
      (_match, number, year) => `${number.padStart(4, '0')}/${year}`
    );
  }

  private static toKey(title: string): string {
    return Utils.normalize(title).replace(/\s+/g, ' ').trim();
  }

  private static parse(text: string): { cells: string[]; line: number }[] {
    const content = text.replace(/^\ufeff/, '');
    const firstLine = content.split(/\r?\n/, 1)[0];
    const separator = [';', '\t', ','].find((item) => firstLine.includes(item));
    const rows: { cells: string[]; line: number }[] = [];
    let cells: string[] = [];
    let cell = '';
    let quoted = false;
    let line = 1;
    let start = 1;

    const endCell = () => {
      const formula = /^="(.*)"$/.exec(cell.trim());
      cells.push((formula?.[1] ?? cell).trim());
      cell = '';
    };
    const endRow = () => {
      endCell();
      if (cells.some(Boolean)) rows.push({ cells, line: start });
      cells = [];
      start = line;
    };

    for (let index = 0; index < content.length; index++) {
      const char = content[index];
      if (char === '\n') line++;

      if (quoted) {
        if (char !== '"') cell += char;
        else if (content[index + 1] === '"') cell += content[++index];
        else quoted = false;
      } else if (char === '"' && cell.trim() === '') {
        cell = '';
        quoted = true;
      } else if (char === separator) endCell();
      else if (char === '\n') endRow();
      else if (char !== '\r') cell += char;
    }
    endRow();
    return rows;
  }
}
