import { ResultsCsv } from './ResultsCsv';

describe('ResultsCsv', () => {
  const parameters: any[] = [
    { parameterId: 1, parameterName: 'Cálcio', inputQuantity: 1 },
    { parameterId: 2, parameterName: 'Areia', inputQuantity: 2 },
  ];
  const protocol = (protocolId: string, catalogId = 5, hasResults = false) =>
    ({ protocolId, clientName: '=José; "Zé"', details: { catalogId, hasResults } } as any);
  const protocols = [
    protocol('0001/2026'),
    protocol('0002/2026', 5, true),
    protocol('0003/2026', 6),
  ];
  const HEADER = 'Protocolo;Cliente;Cálcio;Areia (valor inicial);Areia (valor final)';
  const read = (text: string) =>
    ResultsCsv.read(text, 5, parameters, protocols, 2026);

  it('lê de volta o modelo preenchido', () => {
    const template = ResultsCsv.buildTemplate(parameters, protocols.slice(0, 2));
    expect(read(template).errors[0]).toContain('Nenhuma linha');

    const file = read(template.replace(/;;;?(\r\n|$)/, ';1,5;2;3,25$1'));
    expect(file.errors).toEqual([]);
    expect(file.items).toEqual([
      {
        protocolId: '0001/2026',
        results: [
          { parameterId: 1, valueA: 1.5 },
          { parameterId: 2, valueA: 2, valueB: 3.25 },
        ],
      },
    ]);
  });

  it('aceita vírgula, tabulação, outra ordem e título sem acento', () => {
    const file = read(
      'AREIA (VALOR FINAL),calcio,Obs,protocolo,areia  (valor inicial)\n"1,5",0,x,2/2026,1\n'
    );
    expect(file.errors).toEqual([]);
    expect(file.items[0].results).toEqual([
      { parameterId: 1, valueA: 0 },
      { parameterId: 2, valueA: 1, valueB: 1.5 },
    ]);
    expect(file.replaced).toEqual(['0002/2026']);
    expect(file.ignoredColumns).toEqual(['Obs']);
    expect(read(`${HEADER}\n0001/2026;;1;2;3`.replace(/;/g, '\t')).errors).toEqual([]);
  });

  it('aponta a linha de cada erro', () => {
    const { errors } = read(
      [HEADER, '0009/2026;;1;2;3', '0003/2026;;1;2;3', '0001/2026;;ND;;-3', '0001/2026;;1;2;3', ';;1;2;3'].join('\r\n')
    );
    expect(errors.length).toBe(7);
    expect(errors[0]).toContain('Linha 2, 0009/2026: protocolo não encontrado');
    expect(errors[1]).toContain('outro tipo');
    expect(errors[2]).toContain('Linha 4, 0001/2026: Cálcio: "ND"');
    expect(errors[3]).toContain('preencha');
    expect(errors[5]).toContain('repetido');
    expect(errors[6]).toContain('sem protocolo');
  });

  it('recusa coluna que falta ou se repete', () => {
    expect(read('').errors.length).toBe(1);
    expect(read('Protocolo;Cálcio;Cálcio').errors.length).toBe(3);
  });

  it('não adivinha números ambíguos', () => {
    expect(ResultsCsv.toNumber('1.234,5')).toBe(1234.5);
    expect(ResultsCsv.toNumber('0.234')).toBe(0.234);
    expect(ResultsCsv.toNumber('12.5')).toBe(12.5);
    expect(ResultsCsv.toNumber('1.234')).toContain('ambíguo');
    expect(ResultsCsv.toNumber('1e3')).toContain('não é um número');
  });

  it('lê a codificação antiga do Windows', () => {
    expect(ResultsCsv.decode(new Uint8Array([0x43, 0xe1]).buffer)).toBe('Cá');
    expect(ResultsCsv.decode(new TextEncoder().encode('Cá').buffer as ArrayBuffer)).toBe('Cá');
  });
});
