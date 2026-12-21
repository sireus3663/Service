import logging
from pathlib import Path

LOG_PATH = Path(__file__).resolve().parent / "logs" / "server.log"


def _setup_logger():
    LOG_PATH.parent.mkdir(parents=True, exist_ok=True)
    log = logging.getLogger("service_center")
    log.setLevel(logging.INFO)
    if not log.handlers:
        fmt = logging.Formatter("%(asctime)s | %(levelname)s | %(message)s", "%Y-%m-%d %H:%M:%S")
        fh = logging.FileHandler(LOG_PATH, encoding="utf-8")
        fh.setFormatter(fmt)
        ch = logging.StreamHandler()
        ch.setFormatter(fmt)
        log.addHandler(fh)
        log.addHandler(ch)
    return log


_log = _setup_logger()


def log_info(component: str, msg: str):
    _log.info(f"{component} | {msg}")


def log_warning(component: str, msg: str):
    _log.warning(f"{component} | {msg}")


def log_error(component: str, msg: str):
    _log.error(f"{component} | {msg}")
