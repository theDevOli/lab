-- Guarda em cada protocolo o preço cobrado, para um reajuste do tipo de laudo
-- não criar pendência em protocolos antigos. Rode antes de publicar a API que
-- usa esta coluna. Pode ser rodado mais de uma vez.
BEGIN;

ALTER TABLE document.protocol ADD COLUMN IF NOT EXISTS price DECIMAL(10,2);

-- O preço antigo não foi registrado: os protocolos existentes ficam com o de hoje.
UPDATE document.protocol AS protocol
SET price = catalog.price
FROM parameters.catalog AS catalog
WHERE catalog.catalog_id = protocol.catalog_id AND protocol.price IS NULL;

-- Mudar o ano da entrada move a linha de partição, o que o banco faz com um
-- novo INSERT. Por isso o preço que já veio preenchido é mantido.
CREATE OR REPLACE FUNCTION document.set_protocol_price()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'UPDATE' THEN
        IF NEW.catalog_id IS NOT DISTINCT FROM OLD.catalog_id THEN
            RETURN NEW;
        END IF;
    ELSIF NEW.price IS NOT NULL THEN
        RETURN NEW;
    END IF;

    NEW.price := (SELECT price FROM parameters.catalog WHERE catalog_id = NEW.catalog_id);
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS before_save_protocol_price ON document.protocol;
CREATE TRIGGER before_save_protocol_price
BEFORE INSERT OR UPDATE OF catalog_id ON document.protocol
FOR EACH ROW
EXECUTE FUNCTION document.set_protocol_price();

COMMIT;
