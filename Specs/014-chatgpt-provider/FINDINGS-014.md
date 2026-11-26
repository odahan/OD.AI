# Findings — LOT-014

> Before working on this lot, read the [S.A.W. bootstrap](../../SAW-BOOTSTRAP.md).

## F-014-001 — Qualification base

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T21:47:33  
Finding: The generic account provider remains present in the sources. Its existing tests constitute a starting point. Results attached to the old driver do not count as an evaluation of the new lot.  
Evidence: D-005.  
Destinations: CANDIDATE-014 and G-014-004. The new verdict comes from the OD.AI qualification program.

## F-014-002 — Renewal with multiple vault instances

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T22:08:07  
Finding: The preview.1 protection depended on the identity of a vault object in memory. Two distinct vaults sharing the same folder could read and renew the same token in parallel. The OpenAI contract requires serialization for a shared session between processes.  
Evidence: The qualification creates deterministic contention between two instances linked to the same dummy vault. Only one renewal request proceeds. Both catalogs then use the token recorded after rotation. [OpenAI Contract](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions#refreshing-tokens).  
Destinations: G-014-002 and `IChatGptAccountVault` integration documentation. The host vault carries the inter-process lock.

## F-014-003 — Confirmation of the TextAid V136 workflow

Status: RESOLVED LOCALLY  
Found at: 2026-11-25T22:08:07  
Finding: Olivier confirms that the OpenAI connection works on TextAid V136. This evidence concerns this binary and remains within the scope of TextAid.  
Evidence: Olivier's confirmation in the chat on November 25, 2026. The autonomous probe provides the synthetic integration evidence of the OD.AI provider.  
Destinations: CANDIDATE-014, in accordance with D-005.
