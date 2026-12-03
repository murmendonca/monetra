export const MIN_PASSWORD = 8

/** Mesma regra para criar conta e trocar senha: tamanho mínimo, com letras e números. */
export const passwordIsValid = (p: string) => p.length >= MIN_PASSWORD && /[a-zA-Z]/.test(p) && /\d/.test(p)
