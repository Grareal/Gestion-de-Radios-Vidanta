# -*- coding: utf-8 -*-
"""
Importador del historico Excel -> base GestionDeRadios.
Hojas: RADIOS 2025/2024/2023/2022 (ordenes) y Accesorios de Radios 2026.
Idempotente: borra lo previamente importado (Origen='IMPORT') y recarga.
Uso:  python import_excel.py [--force]
"""
import os, sys, datetime, collections
import openpyxl
import pyodbc

# Ruta al Excel (variable de entorno o valor por defecto).
XLSX = os.environ.get("GDR_XLSX", r"C:/Users/adminemeza/Documents/RadiosApp/ESTATUS DE RADIOS.xlsx")

# Conexion desde variables de entorno (NO poner credenciales en el codigo).
#   set GDR_SERVER=NVO02WINGTETI03\SQLEXPRESS,1433
#   set GDR_UID=Responsiva
#   set GDR_PWD=********
_SERVER = os.environ.get("GDR_SERVER", "NVO02WINGTETI03\\SQLEXPRESS,1433")
_DB     = os.environ.get("GDR_DB", "GestionDeRadios")
_UID    = os.environ.get("GDR_UID", "Responsiva")
_PWD    = os.environ.get("GDR_PWD", "")
if not _PWD:
    sys.exit("ERROR: define la contrasena en la variable de entorno GDR_PWD "
             "(ej. en PowerShell:  $env:GDR_PWD='...';  luego  python import_excel.py)")
CONN = (f"DRIVER={{ODBC Driver 17 for SQL Server}};SERVER={_SERVER};DATABASE={_DB};"
        f"UID={_UID};PWD={_PWD};Encrypt=no;TrustServerCertificate=yes")
FORCE = "--force" in sys.argv

# ---------- helpers de limpieza ----------
def clean(v):
    if v is None: return None
    if isinstance(v, datetime.datetime): return v
    if isinstance(v, datetime.date): return v
    if isinstance(v, float):
        if v.is_integer(): return str(int(v))
        return str(v)
    if isinstance(v, int): return str(v)
    s = str(v).strip()
    if s == "" or s.upper() in ("N/A", "NA", "NULL", "#N/A"): return None
    return s

def as_text(v, maxlen=None):
    v = clean(v)
    if v is None: return None
    s = v if isinstance(v, str) else str(v)
    s = s.strip()
    if maxlen and len(s) > maxlen: s = s[:maxlen]
    return s or None

def as_date(v, anio_default):
    v = clean(v)
    if isinstance(v, datetime.datetime): return v.date()
    if isinstance(v, datetime.date): return v
    if isinstance(v, str):
        for fmt in ("%Y-%m-%d", "%d/%m/%Y", "%m/%d/%Y", "%d-%m-%Y"):
            try: return datetime.datetime.strptime(v[:10], fmt).date()
            except ValueError: pass
    return datetime.date(anio_default, 1, 1)

def as_date_opt(v):
    v = clean(v)
    if isinstance(v, datetime.datetime): return v.date()
    if isinstance(v, datetime.date): return v
    if isinstance(v, str):
        for fmt in ("%Y-%m-%d", "%d/%m/%Y", "%m/%d/%Y"):
            try: return datetime.datetime.strptime(v[:10], fmt).date()
            except ValueError: pass
    return None

def as_clave(v):
    v = clean(v)
    if v is None: return None
    s = str(v).strip()
    return s[:20] if s else None

def as_int(v):
    v = clean(v)
    if v is None: return None
    try: return int(float(v))
    except (ValueError, TypeError): return None

# ---------- normalizador de estatus ----------
def norm_estatus(raw):
    if not raw: return "PENDIENTE"
    s = str(raw).strip().upper()
    def has(*subs): return any(x in s for x in subs)
    if has("NO COMPATIBLE", "NO REPARADO", "NO ENTREGAR"): return "NO_REPARADO"
    if has("DECOMIS"):                                     return "DECOMISADO"
    if has("BAJA"):                                        return "BAJA"
    if has("REMPLAZ", "REEMPLAZ"):                         return "CAMBIO"
    if has("CAMBIO"):                                      return "CAMBIO"
    if has("VENTANILLA"):                                  return "VENTANILLA"
    if has("PASE DE SALIDA", "PDS", "PSD", "PROVEEDOR"):   return "ENVIADO_PROVEEDOR"
    if has("STOCK"):                                       return "STOCK"
    if has("REASIGN", "ASIGN"):                            return "ASIGNADO"
    if has("ENTREGAD", "ODT COMPLETADO"):                  return "ENTREGADO"
    if has("REPARAD"):                                     return "REPARADO"
    if has("PENDIENTE", "PROGRAM"):                        return "PENDIENTE"
    return "PENDIENTE"  # fallback (se conserva el texto original)

# ---------- extractores por hoja ----------
# Devuelve dict de campos de OrdenServicio a partir de una fila (lista de celdas)
def rec_2025_2024(r, anio, hoja):
    def g(i): return r[i] if i < len(r) else None
    return dict(
        fecha=as_date(g(1), anio), serie=as_text(g(2),60), num_inv=as_text(g(3),60),
        marca=None, modelo=as_text(g(4),80), canal=as_text(g(11),60),
        clave=as_clave(g(7)), nombre=as_text(g(5),150), correo=as_text(g(6),150),
        ext=as_text(g(8),20), depto=as_text(g(9),150), falla=as_text(g(10),600),
        estatus_raw=as_text(g(12),120), fecha_rep=as_date_opt(g(13)),
        pase=as_text(g(14),60), folio_baja=as_text(g(15),60), ticket_rec=as_text(g(16),60),
        ods=as_text(g(17),60), partes=as_text(g(18),300), listado=as_text(g(19),200),
        resguardo=as_text(g(20),400), ticket_asig=as_text(g(21),60),
        hoja=hoja, num_excel=as_int(g(0)))

def rec_2023(r, anio, hoja):
    def g(i): return r[i] if i < len(r) else None
    return dict(
        fecha=as_date(g(1), anio), serie=as_text(g(2),60), num_inv=as_text(g(3),60),
        marca=None, modelo=as_text(g(4),80), canal=as_text(g(14),60),
        clave=as_clave(g(9)), nombre=as_text(g(8),150), correo=None,
        ext=as_text(g(10),20), depto=as_text(g(5),150), falla=as_text(g(6),600),
        estatus_raw=as_text(g(7),120), fecha_rep=None,
        pase=as_text(g(11),60), folio_baja=as_text(g(12),60), ticket_rec=as_text(g(13),60),
        ods=as_text(g(15),60), partes=as_text(g(16),300), listado=None,
        resguardo=as_text(g(17),400), ticket_asig=None,
        hoja=hoja, num_excel=None)

def rec_2022(r, anio, hoja):
    def g(i): return r[i] if i < len(r) else None
    # combina REQUISICION + ESTATUS BAJA en resguardo
    extra = " | ".join([x for x in [as_text(g(18)), as_text(g(19))] if x]) or None
    return dict(
        fecha=as_date(g(1), anio), serie=as_text(g(3),60), num_inv=as_text(g(4),60),
        marca=as_text(g(6),60), modelo=as_text(g(5),80), canal=None,
        clave=as_clave(g(11)), nombre=as_text(g(10),150), correo=None,
        ext=as_text(g(12),20), depto=as_text(g(7),150), falla=as_text(g(8),600),
        estatus_raw=as_text(g(9),120), fecha_rep=as_date_opt(g(13)),
        pase=as_text(g(14),60), folio_baja=as_text(g(17),60), ticket_rec=as_text(g(20),60),
        ods=None, partes=None, listado=None,
        resguardo=extra, ticket_asig=None,
        hoja=hoja, num_excel=as_int(g(0)))

def rec_acc(r, anio, hoja):
    def g(i): return r[i] if i < len(r) else None
    seg = " | ".join([x for x in [as_text(g(18)), as_text(g(19))] if x]) or None
    return dict(
        fecha=as_date(g(0), anio), depto=as_text(g(1),150), cantidad=as_int(g(2)),
        articulo=as_text(g(3),120), tipo_modelo=as_text(g(4),120), marca=as_text(g(5),60),
        modelo_radio=as_text(g(6),80), recuperar=as_text(g(7),20),
        nombre=as_text(g(8),150), correo=as_text(g(9),150), ext=as_text(g(10),20),
        folio_baja=as_text(g(11),60), solicitud=as_text(g(12),60), requisicion=as_text(g(13),60),
        ticket_rec=as_text(g(14),60), estatus_raw=as_text(g(15),120), ticket=as_text(g(16),60),
        seguimiento=seg, hoja=hoja, num_excel=None)

SHEETS = [
    ("RADIOS 2025", 2025, 1, rec_2025_2024),
    ("RADIOS 2024", 2024, 1, rec_2025_2024),
    ("RADIOS 2023", 2023, 1, rec_2023),
    ("RADIOS 2022", 2022, 1, rec_2022),
]

def is_empty(r, n=15):
    return all(c is None or (isinstance(c, str) and c.strip() == "") for c in r[:n])

# =====================================================================
def main():
    print("Leyendo Excel...")
    wb = openpyxl.load_workbook(XLSX, read_only=True, data_only=True)

    ordenes, accesorios = [], []
    for name, anio, hdr, fn in SHEETS:
        ws = wb[name]
        cnt = 0
        for i, row in enumerate(ws.iter_rows(values_only=True)):
            if i <= hdr: continue
            row = list(row)
            if is_empty(row): continue
            rec = fn(row, anio, name)
            # descarta filas sin serie, id ni nombre
            if not rec["serie"] and not rec["num_inv"] and not rec["nombre"]: continue
            ordenes.append(rec); cnt += 1
        print(f"  {name}: {cnt} ordenes")

    ws = wb["Accesorios de Radios 2026"]
    cnt = 0
    for i, row in enumerate(ws.iter_rows(values_only=True)):
        if i == 0: continue
        row = list(row)
        if is_empty(row, 8): continue
        rec = rec_acc(row, 2026, "Accesorios de Radios 2026")
        if not rec["articulo"] and not rec["nombre"]: continue
        accesorios.append(rec); cnt += 1
    print(f"  Accesorios 2026: {cnt} registros")
    wb.close()

    cn = pyodbc.connect(CONN, autocommit=False)
    cur = cn.cursor()

    # seguridad: no borrar datos capturados en la app
    cur.execute("SELECT COUNT(*) FROM dbo.OrdenServicio WHERE Origen<>'IMPORT'")
    app_ord = cur.fetchone()[0]
    cur.execute("SELECT COUNT(*) FROM dbo.RegistroAccesorio WHERE Origen<>'IMPORT'")
    app_acc = cur.fetchone()[0]
    if (app_ord or app_acc) and not FORCE:
        print(f"ABORTA: existen {app_ord} ordenes y {app_acc} accesorios capturados en la app. "
              f"Usa --force para continuar (no se tocan, pero confirma).")
        return

    # catalogo de estatus
    cur.execute("SELECT Clave, EstatusId FROM cat.Estatus")
    est = {c: i for c, i in cur.fetchall()}

    print("Limpiando importaciones previas...")
    cur.execute("DELETE FROM dbo.HistorialEstatus WHERE OrdenServicioId IN "
                "(SELECT OrdenServicioId FROM dbo.OrdenServicio WHERE Origen='IMPORT')")
    cur.execute("DELETE FROM dbo.OrdenServicio WHERE Origen='IMPORT'")
    cur.execute("DELETE FROM dbo.RegistroAccesorio WHERE Origen='IMPORT'")
    # radios y colaboradores huerfanos
    cur.execute("DELETE FROM dbo.Radio WHERE RadioId NOT IN (SELECT RadioId FROM dbo.OrdenServicio WHERE RadioId IS NOT NULL)")
    cur.execute("DELETE FROM dbo.Colaborador WHERE ClaveNomina NOT IN "
                "(SELECT ClaveNomina FROM dbo.OrdenServicio WHERE ClaveNomina IS NOT NULL "
                " UNION SELECT ClaveNomina FROM dbo.RegistroAccesorio WHERE ClaveNomina IS NOT NULL)")

    # ---- Colaboradores (cache) ----
    colabs = {}  # clave -> (nombre, correo, ext, depto)
    for r in ordenes:
        c = r["clave"]
        if c:
            colabs[c] = (r["nombre"], r["correo"], r["ext"], r["depto"])
    cur.execute("SELECT ClaveNomina FROM dbo.Colaborador")
    existentes = {row[0] for row in cur.fetchall()}
    nuevos = [(c, n, co, e, d) for c, (n, co, e, d) in colabs.items() if c not in existentes]
    if nuevos:
        cur.fast_executemany = True
        cur.executemany(
            "INSERT INTO dbo.Colaborador (ClaveNomina, Nombre, Correo, Extension, Departamento, ActualizadoEn) "
            "VALUES (?, ?, ?, ?, ?, SYSDATETIME())", nuevos)
    print(f"  Colaboradores nuevos en cache: {len(nuevos)}")

    # ---- Radios (dedup por serie) ----
    serie_to_id = {}
    def get_radio(rec):
        key = (rec["serie"] or "").strip().upper()
        if key and key in serie_to_id:
            return serie_to_id[key]
        cur.execute(
            "INSERT INTO dbo.Radio (Serie, NumeroInventario, Marca, Modelo, Canal, CreadoEn) "
            "OUTPUT INSERTED.RadioId VALUES (?, ?, ?, ?, ?, SYSDATETIME())",
            rec["serie"], rec["num_inv"], rec["marca"], rec["modelo"], rec["canal"])
        rid = cur.fetchone()[0]
        if key: serie_to_id[key] = rid
        return rid

    # ---- Ordenes ----
    print("Insertando ordenes...")
    fallback = collections.Counter()
    hist = []
    n = 0
    for rec in ordenes:
        rid = get_radio(rec)
        clave_norm = norm_estatus(rec["estatus_raw"])
        eid = est.get(clave_norm, est["PENDIENTE"])
        if clave_norm == "PENDIENTE" and rec["estatus_raw"] and \
           "PEND" not in (rec["estatus_raw"] or "").upper():
            fallback[rec["estatus_raw"].upper()] += 1
        cur.execute(
            "INSERT INTO dbo.OrdenServicio "
            "(RadioId, Fecha, ClaveNomina, NombreColaborador, Correo, Extension, Departamento, "
            " ObservacionesFalla, EstatusId, EstatusOriginal, FechaReparacion, PaseSalida, FolioBaja, "
            " TicketRecuperacion, Ods, PartesEmpleadas, Listado, ResguardoObserv, TicketAsignacion, "
            " Origen, HojaOrigen, NumeroOrigenExcel, CreadoPor, CreadoEn) "
            "OUTPUT INSERTED.OrdenServicioId "
            "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,'IMPORT',?,?,'importacion',SYSDATETIME())",
            rid, rec["fecha"], rec["clave"], rec["nombre"], rec["correo"], rec["ext"], rec["depto"],
            rec["falla"], eid, rec["estatus_raw"], rec["fecha_rep"], rec["pase"], rec["folio_baja"],
            rec["ticket_rec"], rec["ods"], rec["partes"], rec["listado"], rec["resguardo"], rec["ticket_asig"],
            rec["hoja"], rec["num_excel"])
        oid = cur.fetchone()[0]
        hist.append((oid, eid))
        n += 1
    print(f"  Ordenes insertadas: {n}")

    # historial inicial
    cur.fast_executemany = True
    cur.executemany(
        "INSERT INTO dbo.HistorialEstatus (OrdenServicioId, EstatusNuevoId, Comentario, CreadoEn) "
        "VALUES (?, ?, N'Importado del historico', SYSDATETIME())", hist)

    # folios
    cur.execute("UPDATE dbo.OrdenServicio SET Folio = CONCAT('OS-', YEAR(Fecha), '-', "
                "RIGHT('00000'+CAST(OrdenServicioId AS VARCHAR(10)),5)) "
                "WHERE Origen='IMPORT' AND Folio IS NULL")

    # ---- Accesorios ----
    print("Insertando accesorios...")
    na = 0
    for rec in accesorios:
        eid = est.get(norm_estatus(rec["estatus_raw"]), est["PENDIENTE"])
        cur.execute(
            "INSERT INTO dbo.RegistroAccesorio "
            "(Fecha, Departamento, Cantidad, Articulo, TipoModelo, Marca, ModeloRadio, Recuperar, "
            " NombreColaborador, Correo, Extension, FolioBaja, Solicitud, Requisicion, TicketRecuperacion, "
            " EstatusId, EstatusOriginal, Ticket, SeguimientoFolio, Origen, HojaOrigen, CreadoPor, CreadoEn) "
            "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,'IMPORT',?,'importacion',SYSDATETIME())",
            rec["fecha"], rec["depto"], rec["cantidad"], rec["articulo"], rec["tipo_modelo"], rec["marca"],
            rec["modelo_radio"], rec["recuperar"], rec["nombre"], rec["correo"], rec["ext"], rec["folio_baja"],
            rec["solicitud"], rec["requisicion"], rec["ticket_rec"], eid, rec["estatus_raw"], rec["ticket"],
            rec["seguimiento"], rec["hoja"])
        na += 1
    cur.execute("UPDATE dbo.RegistroAccesorio SET Folio = CONCAT('ACC-', YEAR(Fecha), '-', "
                "RIGHT('00000'+CAST(RegistroAccesorioId AS VARCHAR(10)),5)) "
                "WHERE Origen='IMPORT' AND Folio IS NULL")
    print(f"  Accesorios insertados: {na}")

    cn.commit()
    print("\nOK. Commit realizado.")
    if fallback:
        print("\nEstatus no reconocidos (se guardaron como PENDIENTE, texto original conservado):")
        for k, v in fallback.most_common():
            print(f"  {v:4d}  {k}")
    cur.close(); cn.close()

if __name__ == "__main__":
    main()
