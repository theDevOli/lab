-- Congela o laudo na emissão, guarda as suas retificações e aceita insumos
-- informados. Rode antes de
-- publicar a API que usa estas colunas. Pode ser rodado mais de uma vez.
BEGIN;

ALTER TABLE document.report
    ADD COLUMN IF NOT EXISTS snapshot JSONB,
    ADD COLUMN IF NOT EXISTS rectifications JSONB NOT NULL DEFAULT '[]';

-- Insumos informados para a cultura, no lugar dos calculados.
ALTER TABLE document.crop_protocol ADD COLUMN IF NOT EXISTS recommendation JSONB;

-- Não há registro de quais laudos já foram baixados. Todos os que têm resultado
-- e data vencida são tratados como emitidos, com o cadastro de hoje.
UPDATE document.report AS report
SET
    snapshot = jsonb_build_object(
        'Report', jsonb_build_object(
            'ProtocolId', protocol.protocol_id,
            'EntryDate', protocol.entry_date,
            'ReportDate', protocol.report_date,
            'IsCollectedByClient', protocol.is_collected_by_client,
            'Results', to_jsonb(report.results),
            'ClientName', client.client_name,
            'ClientTaxId', client.client_tax_id,
            'ClientEmail', client.client_email,
            'ClientPhone', client.client_phone,
            'PropertyName', property.property_name,
            'Location', CONCAT(property.city, ' - ', state.state_code, ', ', property.property_name),
            'Registration', property.registration,
            'Area', property.area,
            'Ccir', property.ccir,
            'ItrNirf', property.itr_nirf,
            'Cei', property.cei,
            'CatalogId', catalog.catalog_id,
            'ReportType', catalog.report_type,
            'SampleType', catalog.sample_type,
            'LabelName', catalog.label_name,
            'Legends', to_jsonb(catalog.legends),
            'CropIds', (
                SELECT COALESCE(jsonb_agg(link.crop_id), '[]'::JSONB)
                FROM document.crop_protocol AS link
                WHERE link.protocol_id = protocol.protocol_id
            ),
            'CropNames', (
                SELECT COALESCE(jsonb_agg(crop.crop_name), '[]'::JSONB)
                FROM document.crop_protocol AS link
                INNER JOIN document.crop AS crop USING (crop_id)
                WHERE link.protocol_id = protocol.protocol_id
            )
        ),
        'Parameters', (
            SELECT COALESCE(jsonb_agg(jsonb_build_object(
                'ParameterId', parameter.parameter_id,
                'CatalogId', parameter.catalog_id,
                'ParameterName', parameter.parameter_name,
                'Unit', parameter.unit,
                'InputQuantity', parameter.input_quantity,
                'OfficialDoc', parameter.official_doc,
                'Vmp', parameter.vmp,
                'Equation', parameter.equation
            ) ORDER BY parameter.parameter_id), '[]'::JSONB)
            FROM parameters.parameter AS parameter
            WHERE parameter.catalog_id = catalog.catalog_id
        )
    )
FROM
    document.protocol AS protocol
    INNER JOIN customers.client AS client USING (client_id)
    INNER JOIN customers.property AS property USING (property_id)
    INNER JOIN utils.state AS state ON state.state_id = property.state_id
    INNER JOIN parameters.catalog AS catalog USING (catalog_id)
WHERE
    protocol.report_id = report.report_id
    AND report.snapshot IS NULL
    AND CARDINALITY(report.results) > 0
    AND COALESCE(protocol.report_date <= (NOW() AT TIME ZONE 'America/Sao_Paulo')::DATE, TRUE);

COMMIT;
